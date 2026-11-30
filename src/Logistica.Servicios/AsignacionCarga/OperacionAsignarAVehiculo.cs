using System.Globalization;
using Logistica.Dominio.Entidades;
using Logistica.Dominio.Enumeraciones;
using Logistica.Dominio.Excepciones;
using Logistica.Servicios.Auditoria;
using Logistica.Servicios.Despacho;

namespace Logistica.Servicios.AsignacionCarga;

/// <summary>
/// Operacion revertible que asigna el pedido del frente de la cola de despacho a un vehiculo: lo despacha, lo carga en
/// el vehiculo y lo pasa a <see cref="EstadoPedido.AsignadoAVehiculo"/>. Revertir lo descarga, lo regresa por
/// transiciones validas (AsignadoAVehiculo -&gt; Despachado -&gt; EnColaDespacho) y lo reencola en su posicion exacta.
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

    /// <summary>Prepara la asignacion (no la aplica hasta <see cref="Ejecutar"/>).</summary>
    /// <param name="despacho">Servicio de despacho.</param>
    /// <param name="vehiculo">Vehiculo destino.</param>
    /// <param name="pedido">Pedido que se espera en el frente de la cola.</param>
    /// <exception cref="ArgumentNullException">Si algun argumento es <c>null</c>.</exception>
    public OperacionAsignarAVehiculo(ServicioDespacho despacho, Vehiculo vehiculo, Pedido pedido)
    {
        _despacho = despacho ?? throw new ArgumentNullException(nameof(despacho));
        _vehiculo = vehiculo ?? throw new ArgumentNullException(nameof(vehiculo));
        _pedido = pedido ?? throw new ArgumentNullException(nameof(pedido));
    }

    /// <summary>Pedido que asigna esta operacion.</summary>
    public Pedido Pedido => _pedido;

    /// <summary>Vehiculo al que se asigna.</summary>
    public Vehiculo Vehiculo => _vehiculo;

    /// <inheritdoc/>
    public string Descripcion =>
        $"Asignar pedido {_pedido.Folio} ({_pedido.Prioridad}, {_pedido.PesoTotalKg.ToString("0.##", CultureInfo.InvariantCulture)} kg) al vehiculo {_vehiculo.Placa}";

    /// <summary>Despacha el pedido del frente, lo carga y lo marca AsignadoAVehiculo.</summary>
    /// <exception cref="ReglaDeNegocioException">Si el pedido ya no es el siguiente de la cola o ya no cabe (nada cambia).</exception>
    public void Ejecutar()
    {
        if (!_despacho.IntentarVerSiguiente(out Pedido? siguiente) || !ReferenceEquals(siguiente, _pedido))
        {
            throw new ReglaDeNegocioException($"El pedido {_pedido.Folio} ya no es el siguiente de la cola de despacho.");
        }

        if (!_vehiculo.Cabe(_pedido.PesoTotalKg))
        {
            throw new ReglaDeNegocioException($"El pedido {_pedido.Folio} ya no cabe en el vehiculo {_vehiculo.Placa}.");
        }

        _despacho.DespacharSiguiente(); // EnColaDespacho -> Despachado
        try
        {
            _vehiculo.Cargar(_pedido);
        }
        catch
        {
            _pedido.CambiarEstado(EstadoPedido.EnColaDespacho);
            _despacho.Reencolar(_pedido);
            throw;
        }

        _pedido.CambiarEstado(EstadoPedido.AsignadoAVehiculo);
    }

    /// <summary>Descarga el pedido, lo regresa a EnColaDespacho y lo reencola.</summary>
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
        _pedido.CambiarEstado(EstadoPedido.EnColaDespacho);
        try
        {
            _despacho.Reencolar(_pedido);
        }
        catch
        {
            _pedido.CambiarEstado(EstadoPedido.Despachado);
            _pedido.CambiarEstado(EstadoPedido.AsignadoAVehiculo);
            _vehiculo.Cargar(_pedido);
            throw;
        }
    }
}
