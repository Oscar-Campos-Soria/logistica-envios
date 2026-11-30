using Logistica.Dominio.Entidades;
using Logistica.Dominio.Enumeraciones;
using Logistica.Dominio.Excepciones;
using Logistica.Servicios.Auditoria;

namespace Logistica.Servicios.Reparto;

/// <summary>
/// Operacion revertible "entrega fallida": EnRuta -&gt; Despachado, se descarga y entra al FRENTE de los despachados
/// pendientes de carga. Revertir lo retira de ahi, lo vuelve a cargar y a EnRuta.
/// </summary>
/// <remarks>Ejecutar O(f · m), Revertir O(p + m); espacio O(1).</remarks>
public sealed class OperacionEntregaFallida : IOperacionRevertible
{
    private readonly ServicioReparto _reparto;
    private readonly long _folio;
    private readonly string _motivo;
    private Vehiculo? _vehiculo;

    internal OperacionEntregaFallida(ServicioReparto reparto, long folio, string motivo)
    {
        _reparto = reparto;
        _folio = folio;
        _motivo = motivo;
    }

    /// <summary>Pedido devuelto al almacen en la ultima ejecucion; <c>null</c> si no se ha ejecutado.</summary>
    public Pedido? Pedido { get; private set; }

    /// <inheritdoc/>
    public string Descripcion => $"Entrega fallida del pedido {_folio}{(_vehiculo is null ? string.Empty : $" (vehiculo {_vehiculo.Placa})")}: {_motivo}";

    /// <inheritdoc/>
    public void Ejecutar()
    {
        (Vehiculo vehiculo, Pedido pedido) = _reparto.LocalizarEnRuta(_folio);
        pedido.CambiarEstado(EstadoPedido.Despachado);
        vehiculo.Descargar(_folio);
        _reparto.Despacho.DevolverAlFrenteDeCarga(pedido);
        _reparto.SumarEntregasFallidas(1);
        _vehiculo = vehiculo;
        Pedido = pedido;
    }

    /// <inheritdoc/>
    /// <exception cref="ReglaDeNegocioException">Si el pedido ya se reasigno (no esta Despachado y pendiente de carga) o el vehiculo ya no esta en ruta.</exception>
    public void Revertir()
    {
        if (Pedido is null || _vehiculo is null || Pedido.Estado != EstadoPedido.Despachado
            || _vehiculo.Estado != EstadoVehiculo.EnRuta || !_reparto.Despacho.EstaPendienteDeCarga(Pedido)
            || !_vehiculo.Cabe(Pedido.PesoTotalKg))
        {
            throw new ReglaDeNegocioException($"No se puede revertir la entrega fallida del pedido {_folio}: el pedido o su vehiculo ya cambiaron.");
        }

        _reparto.Despacho.RetirarDePendientesDeCarga(Pedido);
        _vehiculo.CargarPorReversion(Pedido);
        Pedido.CambiarEstadoPorReversion(EstadoPedido.EnRuta);
        _reparto.SumarEntregasFallidas(-1);
    }
}
