using Logistica.Dominio.Entidades;
using Logistica.Dominio.Enumeraciones;
using Logistica.Dominio.Excepciones;
using Logistica.Servicios.Auditoria;

namespace Logistica.Servicios.Reparto;

/// <summary>Operacion revertible "confirmar entrega": EnRuta -&gt; Entregado y se descarga. Revertir lo vuelve a cargar y a EnRuta.</summary>
/// <remarks>Ejecutar O(f · m), Revertir O(m); espacio O(1).</remarks>
public sealed class OperacionConfirmarEntrega : IOperacionRevertible
{
    private readonly ServicioReparto _reparto;
    private readonly long _folio;
    private Vehiculo? _vehiculo;

    internal OperacionConfirmarEntrega(ServicioReparto reparto, long folio)
    {
        _reparto = reparto;
        _folio = folio;
    }

    /// <summary>Pedido entregado en la ultima ejecucion; <c>null</c> si no se ha ejecutado.</summary>
    public Pedido? Pedido { get; private set; }

    /// <inheritdoc/>
    public string Descripcion => $"Confirmar entrega del pedido {_folio}{(_vehiculo is null ? string.Empty : $" (vehiculo {_vehiculo.Placa})")}";

    /// <inheritdoc/>
    public void Ejecutar()
    {
        (Vehiculo vehiculo, Pedido pedido) = _reparto.LocalizarEnRuta(_folio);
        pedido.CambiarEstado(EstadoPedido.Entregado);
        vehiculo.Descargar(_folio);
        _reparto.SumarEntregados(1);
        _vehiculo = vehiculo;
        Pedido = pedido;
    }

    /// <inheritdoc/>
    /// <exception cref="ReglaDeNegocioException">Si el pedido ya no esta Entregado o el vehiculo ya no esta en ruta.</exception>
    public void Revertir()
    {
        if (Pedido is null || _vehiculo is null || Pedido.Estado != EstadoPedido.Entregado || _vehiculo.Estado != EstadoVehiculo.EnRuta)
        {
            throw new ReglaDeNegocioException($"No se puede revertir la entrega del pedido {_folio}: el pedido o su vehiculo ya cambiaron.");
        }

        _vehiculo.CargarPorReversion(Pedido); // si no cabe lanza y nada cambia
        Pedido.CambiarEstadoPorReversion(EstadoPedido.EnRuta);
        _reparto.SumarEntregados(-1);
    }
}
