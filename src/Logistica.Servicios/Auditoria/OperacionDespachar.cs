using Logistica.Dominio.Entidades;
using Logistica.Dominio.Enumeraciones;
using Logistica.Dominio.Excepciones;
using Logistica.Servicios.Despacho;

namespace Logistica.Servicios.Auditoria;

/// <summary>
/// Despacha el siguiente pedido de la cola de prioridad (queda en "pendientes de carga"). Revertir lo retira de
/// pendientes de carga, lo regresa a <see cref="EstadoPedido.EnColaDespacho"/> y lo reencola en su posicion exacta (la
/// clave de prioridad es determinista). Si ya se asigno a un vehiculo, primero hay que deshacer esa asignacion.
/// </summary>
/// <remarks>
/// <para>REHACER despacha el MISMO pedido que la primera vez: antes de despachar verifica que siga siendo el siguiente
/// de la cola; si entretanto llego otro mas urgente, lanza <see cref="ReglaDeNegocioException"/> sin modificar nada
/// (la operacion se queda disponible para rehacer).</para>
/// <para>Ejecutar y Revertir: O(log n) en tiempo, O(1) en espacio.</para>
/// </remarks>
public sealed class OperacionDespachar : IOperacionRevertible
{
    private readonly ServicioDespacho _despacho;

    /// <summary>Prepara el despacho (no lo aplica hasta <see cref="Ejecutar"/>).</summary>
    /// <param name="despacho">Servicio de despacho.</param>
    /// <exception cref="ArgumentNullException">Si el servicio es <c>null</c>.</exception>
    public OperacionDespachar(ServicioDespacho despacho)
    {
        _despacho = despacho ?? throw new ArgumentNullException(nameof(despacho));
    }

    /// <summary>Pedido despachado, o <c>null</c> si la operacion aun no se ejecuta.</summary>
    public Pedido? PedidoDespachado { get; private set; }

    /// <inheritdoc/>
    public string Descripcion => PedidoDespachado is null
        ? "Despachar el siguiente pedido"
        : $"Despachar pedido {PedidoDespachado.Folio} ({PedidoDespachado.Prioridad})";

    /// <summary>Despacha el siguiente pedido (o, al rehacer, el mismo pedido de la primera vez).</summary>
    /// <exception cref="Estructuras.Excepciones.EstructuraVaciaException">Si la cola de despacho esta vacia.</exception>
    /// <exception cref="ReglaDeNegocioException">Al rehacer, si el pedido ya no es el siguiente de la cola.</exception>
    public void Ejecutar()
    {
        if (PedidoDespachado is not null && !ReferenceEquals(_despacho.VerSiguiente(), PedidoDespachado))
        {
            throw new ReglaDeNegocioException(
                $"No se puede rehacer: el pedido {PedidoDespachado.Folio} ya no es el siguiente en la cola de despacho.");
        }

        PedidoDespachado = _despacho.DespacharSiguiente();
    }

    /// <summary>Regresa el pedido a EnColaDespacho y lo reencola.</summary>
    /// <exception cref="ReglaDeNegocioException">Si no se ha ejecutado o si el pedido ya no esta Despachado en pendientes de carga.</exception>
    public void Revertir()
    {
        Pedido pedido = PedidoDespachado ?? throw new ReglaDeNegocioException("No se puede revertir un despacho que no se ha ejecutado.");
        if (pedido.Estado != EstadoPedido.Despachado || !_despacho.EstaPendienteDeCarga(pedido))
        {
            throw new ReglaDeNegocioException(
                $"No se puede revertir: el pedido {pedido.Folio} esta {pedido.Estado} y ya no espera carga (deshaga primero su asignacion).");
        }

        _despacho.RetirarDePendientesDeCarga(pedido);
        EstadoPedido anterior = pedido.CambiarEstadoPorReversion(EstadoPedido.EnColaDespacho);
        try
        {
            _despacho.Reencolar(pedido);
        }
        catch
        {
            pedido.CambiarEstadoPorReversion(anterior); // no dejar el estado a medias
            _despacho.RegresarAlFinalDeCarga(pedido);
            throw;
        }
    }
}
