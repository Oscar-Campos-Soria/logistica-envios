using System.Globalization;
using Logistica.Dominio.Entidades;
using Logistica.Dominio.Enumeraciones;
using Logistica.Dominio.Excepciones;
using Logistica.Servicios.Auditoria;
using Logistica.Servicios.Despacho;

namespace Logistica.Servicios.AsignacionCarga;

/// <summary>
/// Operacion revertible que asigna un pedido a un vehiculo y lo pasa a <see cref="EstadoPedido.AsignadoAVehiculo"/>.
/// Segun <see cref="OrigenAsignacion"/> lo toma del frente de la cola de prioridad (despachandolo en la misma operacion)
/// o del frente de los despachados pendientes de carga. Revertir lo descarga y lo devuelve exactamente a donde estaba:
/// AsignadoAVehiculo -&gt; Despachado -&gt; EnColaDespacho y reencolado, o AsignadoAVehiculo -&gt; Despachado y al frente
/// de pendientes de carga (siempre por transiciones validas de la matriz).
/// </summary>
/// <remarks>
/// <para>Al ejecutar (y al rehacer) verifica que el pedido siga siendo el siguiente de la cola y que siga cabiendo;
/// si no, lanza <see cref="ReglaDeNegocioException"/> sin modificar nada. Si una etapa intermedia falla, deshace las
/// anteriores antes de propagar la excepcion.</para>
/// <para>Ejecutar y Revertir: O(log n + m) en tiempo (cola de prioridad + pedidos m del vehiculo), O(1) en espacio.</para>
/// </remarks>
public sealed class OperacionAsignarAVehiculo : IOperacionRevertible
{
    private readonly ServicioDespacho _despacho;
    private readonly Vehiculo _vehiculo;
    private readonly Pedido _pedido;
    private readonly OrigenAsignacion _origen;

    /// <summary>Prepara la asignacion (no la aplica hasta <see cref="Ejecutar"/>).</summary>
    /// <param name="despacho">Servicio de despacho.</param>
    /// <param name="vehiculo">Vehiculo destino.</param>
    /// <param name="pedido">Pedido que se espera en el frente del origen.</param>
    /// <param name="origen">De donde se toma el pedido.</param>
    /// <exception cref="ArgumentNullException">Si algun argumento es <c>null</c>.</exception>
    public OperacionAsignarAVehiculo(ServicioDespacho despacho, Vehiculo vehiculo, Pedido pedido, OrigenAsignacion origen = OrigenAsignacion.ColaDespacho)
    {
        _origen = origen;
        _despacho = despacho ?? throw new ArgumentNullException(nameof(despacho));
        _vehiculo = vehiculo ?? throw new ArgumentNullException(nameof(vehiculo));
        _pedido = pedido ?? throw new ArgumentNullException(nameof(pedido));
    }

    /// <summary>Pedido que asigna esta operacion.</summary>
    public Pedido Pedido => _pedido;

    /// <summary>Vehiculo al que se asigna.</summary>
    public Vehiculo Vehiculo => _vehiculo;

    /// <summary>Origen del pedido.</summary>
    public OrigenAsignacion Origen => _origen;

    /// <inheritdoc/>
    public string Descripcion =>
        $"Asignar pedido {_pedido.Folio} ({_pedido.Prioridad}, {_pedido.PesoTotalKg.ToString("0.##", CultureInfo.InvariantCulture)} kg) al vehiculo {_vehiculo.Placa}";

    /// <summary>Toma el pedido del frente de su origen, lo carga y lo marca AsignadoAVehiculo.</summary>
    /// <exception cref="ReglaDeNegocioException">Si el pedido ya no es el siguiente, el vehiculo esta en ruta o el pedido ya no cabe (nada cambia).</exception>
    public void Ejecutar()
    {
        ValidarAntesDeEjecutar();
        if (_origen == OrigenAsignacion.ColaDespacho)
        {
            _despacho.DespacharParaCarga(); // EnColaDespacho -> Despachado
        }
        else
        {
            _despacho.TomarSiguienteDeCarga(); // ya estaba Despachado
        }

        try
        {
            _vehiculo.Cargar(_pedido);
        }
        catch
        {
            RegresarAlOrigen();
            throw;
        }

        _pedido.CambiarEstado(EstadoPedido.AsignadoAVehiculo);
    }

    /// <summary>Descarga el pedido y lo devuelve a su origen (cola de prioridad o frente de pendientes de carga).</summary>
    /// <exception cref="ReglaDeNegocioException">Si el pedido ya no esta AsignadoAVehiculo en este vehiculo (nada cambia).</exception>
    public void Revertir()
    {
        if (_pedido.Estado != EstadoPedido.AsignadoAVehiculo || !_vehiculo.Contiene(_pedido.Folio))
        {
            throw new ReglaDeNegocioException(
                $"No se puede revertir: el pedido {_pedido.Folio} esta {_pedido.Estado} y {(_vehiculo.Contiene(_pedido.Folio) ? "si" : "no")} esta en el vehiculo {_vehiculo.Placa}.");
        }

        _vehiculo.Descargar(_pedido.Folio);
        _pedido.CambiarEstado(EstadoPedido.Despachado);
        try
        {
            RegresarAlOrigen();
        }
        catch
        {
            if (_pedido.Estado == EstadoPedido.EnColaDespacho)
            {
                _pedido.CambiarEstado(EstadoPedido.Despachado);
            }

            _pedido.CambiarEstado(EstadoPedido.AsignadoAVehiculo);
            _vehiculo.Cargar(_pedido);
            throw;
        }
    }

    /// <summary>Precondiciones de <see cref="Ejecutar"/>; se revisan ANTES de tocar el despacho o el vehiculo.</summary>
    private void ValidarAntesDeEjecutar()
    {
        Pedido? siguiente;
        bool esElSiguiente = _origen == OrigenAsignacion.ColaDespacho
            ? _despacho.IntentarVerSiguiente(out siguiente)
            : _despacho.IntentarVerSiguienteDeCarga(out siguiente);
        if (!esElSiguiente || !ReferenceEquals(siguiente, _pedido))
        {
            throw new ReglaDeNegocioException($"El pedido {_pedido.Folio} ya no es el siguiente de {(_origen == OrigenAsignacion.ColaDespacho ? "la cola de despacho" : "los pendientes de carga")}.");
        }

        if (_vehiculo.Estado != EstadoVehiculo.EnBase)
        {
            throw new ReglaDeNegocioException($"El vehiculo {_vehiculo.Placa} esta en ruta: no acepta carga hasta regresar a su base.");
        }

        if (!_vehiculo.Cabe(_pedido.PesoTotalKg))
        {
            throw new ReglaDeNegocioException($"El pedido {_pedido.Folio} ya no cabe en el vehiculo {_vehiculo.Placa}.");
        }
    }

    /// <summary>Con el pedido en Despachado, lo devuelve a la cola de prioridad o al frente de pendientes de carga.</summary>
    private void RegresarAlOrigen()
    {
        if (_origen == OrigenAsignacion.ColaDespacho)
        {
            _pedido.CambiarEstado(EstadoPedido.EnColaDespacho);
            _despacho.Reencolar(_pedido);
        }
        else
        {
            _despacho.DevolverAlFrenteDeCarga(_pedido);
        }
    }
}
