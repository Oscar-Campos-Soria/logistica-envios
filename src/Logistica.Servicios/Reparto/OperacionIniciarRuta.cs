using Logistica.Dominio.Entidades;
using Logistica.Dominio.Enumeraciones;
using Logistica.Dominio.Excepciones;
using Logistica.Servicios.Auditoria;
using Logistica.Servicios.Ruteo;

namespace Logistica.Servicios.Reparto;

/// <summary>
/// Operacion revertible "iniciar ruta": todos los pedidos del vehiculo AsignadoAVehiculo -&gt; EnRuta, el vehiculo
/// EnBase -&gt; EnRuta y se guarda su recorrido. Revertir lo deja todo como estaba.
/// </summary>
/// <remarks>Ejecutar O(m + planificacion), Revertir O(m^2) (verifica que cada pedido siga cargado); espacio O(m).</remarks>
public sealed class OperacionIniciarRuta : IOperacionRevertible
{
    private readonly ServicioReparto _reparto;
    private readonly Vehiculo _vehiculo;
    private Pedido[] _pedidos = Array.Empty<Pedido>();

    internal OperacionIniciarRuta(ServicioReparto reparto, Vehiculo vehiculo)
    {
        _reparto = reparto;
        _vehiculo = vehiculo;
    }

    /// <summary>Recorrido calculado en la ultima ejecucion; <c>null</c> si no se ha ejecutado.</summary>
    public RecorridoVehiculo? Recorrido { get; private set; }

    /// <inheritdoc/>
    public string Descripcion => $"Iniciar ruta del vehiculo {_vehiculo.Placa} con {(_pedidos.Length > 0 ? _pedidos.Length : _vehiculo.CantidadPedidos)} pedido(s)";

    /// <summary>Valida todo y planifica ANTES de modificar: si algo falla, nada cambia.</summary>
    /// <exception cref="ReglaDeNegocioException">Si el vehiculo ya esta en ruta, no tiene carga o algun pedido no esta AsignadoAVehiculo.</exception>
    public void Ejecutar()
    {
        if (_vehiculo.Estado != EstadoVehiculo.EnBase)
        {
            throw new ReglaDeNegocioException($"El vehiculo {_vehiculo.Placa} ya esta en ruta.");
        }

        Pedido[] pedidos = _vehiculo.Pedidos();
        if (pedidos.Length == 0)
        {
            throw new ReglaDeNegocioException($"El vehiculo {_vehiculo.Placa} no tiene carga: no hay nada que repartir.");
        }

        foreach (Pedido pedido in pedidos)
        {
            if (pedido.Estado != EstadoPedido.AsignadoAVehiculo)
            {
                throw new ReglaDeNegocioException($"El pedido {pedido.Folio} esta {pedido.Estado}, se esperaba AsignadoAVehiculo.");
            }
        }

        RecorridoVehiculo recorrido = _reparto.Ruteo.PlanificarRecorrido(_vehiculo);
        foreach (Pedido pedido in pedidos)
        {
            pedido.CambiarEstado(EstadoPedido.EnRuta);
        }

        _vehiculo.IniciarRuta();
        _reparto.GuardarRecorrido(_vehiculo.Placa, recorrido);
        _pedidos = pedidos;
        Recorrido = recorrido;
    }

    /// <summary>Pedidos EnRuta -&gt; AsignadoAVehiculo, vehiculo a su base y se olvida el recorrido.</summary>
    /// <exception cref="ReglaDeNegocioException">Si el vehiculo ya no esta en ruta o su carga cambio (algun pedido se entrego o fallo).</exception>
    public void Revertir()
    {
        bool intacta = _vehiculo.Estado == EstadoVehiculo.EnRuta && _vehiculo.CantidadPedidos == _pedidos.Length;
        foreach (Pedido pedido in _pedidos)
        {
            intacta = intacta && pedido.Estado == EstadoPedido.EnRuta && _vehiculo.Contiene(pedido.Folio);
        }

        if (!intacta)
        {
            throw new ReglaDeNegocioException($"No se puede revertir: la ruta del vehiculo {_vehiculo.Placa} ya cambio.");
        }

        foreach (Pedido pedido in _pedidos)
        {
            pedido.CambiarEstadoPorReversion(EstadoPedido.AsignadoAVehiculo);
        }

        _vehiculo.RegresarABase();
        _reparto.QuitarRecorrido(_vehiculo.Placa);
    }
}
