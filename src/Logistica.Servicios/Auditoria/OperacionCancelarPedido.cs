using Logistica.Dominio.Entidades;
using Logistica.Dominio.Enumeraciones;
using Logistica.Dominio.Excepciones;
using Logistica.Servicios.Despacho;

namespace Logistica.Servicios.Auditoria;

/// <summary>
/// Cancela un pedido que espera en el despacho (buffer o cola). Revertir lo devuelve a donde estaba: si el despacho
/// ya lo habia descartado del monticulo, lo reinserta de verdad (ver <see cref="ServicioDespacho.RestaurarCancelacion"/>).
/// Es la forma correcta de cancelar pedidos que estan en el despacho; <see cref="OperacionCambiarEstado"/> solo cambia
/// el estado y no conoce el monticulo.
/// </summary>
/// <remarks>Ejecutar O(1) promedio; Revertir O(log n). Espacio O(1).</remarks>
public sealed class OperacionCancelarPedido : IOperacionRevertible
{
    private readonly ServicioDespacho _despacho;
    private readonly long _folio;
    private Pedido? _pedido;
    private EstadoPedido _estadoAnterior;

    /// <summary>Prepara la cancelacion (no la aplica hasta <see cref="Ejecutar"/>).</summary>
    /// <param name="despacho">Servicio de despacho.</param>
    /// <param name="folio">Folio del pedido.</param>
    /// <exception cref="ArgumentNullException">Si el servicio es <c>null</c>.</exception>
    public OperacionCancelarPedido(ServicioDespacho despacho, long folio)
    {
        _despacho = despacho ?? throw new ArgumentNullException(nameof(despacho));
        _folio = folio;
    }

    /// <inheritdoc/>
    public string Descripcion => $"Cancelar pedido {_folio}";

    /// <summary>Cancela el pedido y recuerda su estado anterior.</summary>
    /// <exception cref="Estructuras.Excepciones.ClaveNoEncontradaException">Si el folio no esta en el despacho.</exception>
    public void Ejecutar()
    {
        _pedido = _despacho.Cancelar(_folio, out _estadoAnterior);
    }

    /// <summary>Restaura el pedido en el buffer o en la cola.</summary>
    /// <exception cref="ReglaDeNegocioException">Si no se ha ejecutado o el pedido ya no esta Cancelado.</exception>
    public void Revertir()
    {
        Pedido pedido = _pedido ?? throw new ReglaDeNegocioException("No se puede revertir una cancelacion que no se ha ejecutado.");
        _despacho.RestaurarCancelacion(pedido, _estadoAnterior);
    }
}
