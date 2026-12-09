using Logistica.Dominio.Entidades;
using Logistica.Dominio.Enumeraciones;
using Logistica.Dominio.Excepciones;
using Logistica.Estructuras.Excepciones;
using Logistica.Estructuras.NoLineales.Hash;
using Logistica.Servicios.Auditoria;
using Logistica.Servicios.Despacho;
using Logistica.Servicios.Flota;
using Logistica.Servicios.Ruteo;

namespace Logistica.Servicios.Reparto;

/// <summary>
/// Cierra el ciclo de vida del pedido: un vehiculo con carga sale a ruta (sus pedidos pasan a EnRuta y se planifica su
/// recorrido), cada pedido se ENTREGA o se registra como entrega FALLIDA (regresa al almacen, al frente de los despachados
/// pendientes de carga, para reasignarse) y, ya vacio, el vehiculo FINALIZA la ruta y regresa a su base.
/// </summary>
/// <remarks>
/// <para><b>Auditoria.</b> Las cuatro acciones son operaciones del patron Command (<see cref="OperacionIniciarRuta"/>,
/// <see cref="OperacionConfirmarEntrega"/>, <see cref="OperacionEntregaFallida"/>, <see cref="OperacionFinalizarRuta"/>)
/// ejecutadas por la <see cref="ServicioAuditoria"/>: se pueden deshacer y rehacer, y si el historial esta lleno no se
/// ejecutan (<see cref="DesbordamientoException"/>).</para>
/// <para><b>Estructuras.</b> <see cref="TablaHash{TClave, TValor}"/> placa -&gt; vehiculo y placa -&gt; recorrido
/// actual (O(1) promedio). Un pedido se localiza por folio recorriendo la carga de la flota (O(f · m)); el servicio NO
/// guarda los pedidos entregados (solo los cuenta), asi que no los retiene en memoria.</para>
/// <para>Notacion: f = vehiculos, m = pedidos por vehiculo, k = paradas del recorrido, p = despachados pendientes de carga.</para>
/// </remarks>
public sealed class ServicioReparto
{
    private readonly ServicioFlota _flota;
    private readonly TablaHash<string, RecorridoVehiculo> _recorridos = new();
    private readonly ServicioAuditoria _auditoria;

    /// <summary>Crea el servicio sobre una flota fija (se copia en un <see cref="ServicioFlota"/> propio).</summary>
    /// <param name="despacho">Despacho, para devolver las entregas fallidas a los pendientes de carga.</param>
    /// <param name="ruteo">Ruteo, para planificar el recorrido al iniciar la ruta.</param>
    /// <param name="auditoria">Auditoria que ejecuta y revierte las operaciones.</param>
    /// <param name="flota">Vehiculos (los mismos objetos que usa la asignacion de carga). El arreglo se copia.</param>
    /// <exception cref="ArgumentNullException">Si algun argumento o vehiculo es <c>null</c>.</exception>
    /// <exception cref="ArgumentException">Si hay placas repetidas.</exception>
    public ServicioReparto(ServicioDespacho despacho, ServicioRuteo ruteo, ServicioAuditoria auditoria, Vehiculo[] flota)
        : this(despacho, ruteo, auditoria, new ServicioFlota(flota ?? throw new ArgumentNullException(nameof(flota))))
    {
    }

    /// <summary>Crea el servicio sobre la flota compartida (ve las altas y bajas de vehiculos).</summary>
    /// <param name="despacho">Despacho, para devolver las entregas fallidas a los pendientes de carga.</param>
    /// <param name="ruteo">Ruteo, para planificar el recorrido al iniciar la ruta.</param>
    /// <param name="auditoria">Auditoria que ejecuta y revierte las operaciones.</param>
    /// <param name="flota">Flota compartida.</param>
    /// <exception cref="ArgumentNullException">Si algun argumento es <c>null</c>.</exception>
    public ServicioReparto(ServicioDespacho despacho, ServicioRuteo ruteo, ServicioAuditoria auditoria, ServicioFlota flota)
    {
        Despacho = despacho ?? throw new ArgumentNullException(nameof(despacho));
        Ruteo = ruteo ?? throw new ArgumentNullException(nameof(ruteo));
        _auditoria = auditoria ?? throw new ArgumentNullException(nameof(auditoria));
        _flota = flota ?? throw new ArgumentNullException(nameof(flota));
    }

    /// <summary>Pedidos entregados (confirmados y no deshechos).</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public int CantidadEntregados { get; private set; }

    /// <summary>Entregas fallidas registradas (y no deshechas).</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public int CantidadEntregasFallidas { get; private set; }

    internal ServicioDespacho Despacho { get; }

    internal ServicioRuteo Ruteo { get; }

    /// <summary>Saca a ruta un vehiculo en base con carga: sus pedidos pasan a EnRuta y se planifica su recorrido.</summary>
    /// <remarks>Tiempo O(m + k · (V + E) log V + k^2) por la planificacion (vecino mas cercano), espacio O(m + k · V).</remarks>
    /// <param name="placa">Placa del vehiculo.</param>
    /// <returns>El recorrido planificado (tambien queda en <see cref="RecorridoActual"/>).</returns>
    /// <exception cref="ClaveNoEncontradaException">Si la placa no existe o algun domicilio no esta en la red.</exception>
    /// <exception cref="ReglaDeNegocioException">Si el vehiculo ya esta en ruta, no tiene carga o algun pedido no esta AsignadoAVehiculo.</exception>
    /// <exception cref="DesbordamientoException">Si el historial de la auditoria esta lleno (no se ejecuta).</exception>
    public RecorridoVehiculo IniciarRuta(string placa)
    {
        var operacion = new OperacionIniciarRuta(this, ObtenerVehiculo(placa));
        _auditoria.Ejecutar(operacion);
        return operacion.Recorrido!;
    }

    /// <summary>Confirma la entrega: el pedido pasa de EnRuta a Entregado y se descarga del vehiculo.</summary>
    /// <remarks>Tiempo O(f · m), espacio O(1).</remarks>
    /// <param name="folio">Folio del pedido.</param>
    /// <returns>El pedido entregado.</returns>
    /// <exception cref="ClaveNoEncontradaException">Si el pedido no esta cargado en ningun vehiculo.</exception>
    /// <exception cref="ReglaDeNegocioException">Si esta cargado pero no EnRuta (el vehiculo sigue en base).</exception>
    /// <exception cref="DesbordamientoException">Si el historial de la auditoria esta lleno (no se ejecuta).</exception>
    public Pedido ConfirmarEntrega(long folio)
    {
        var operacion = new OperacionConfirmarEntrega(this, folio);
        _auditoria.Ejecutar(operacion);
        return operacion.Pedido!;
    }

    /// <summary>
    /// Registra una entrega fallida: el pedido pasa de EnRuta a Despachado, se descarga y entra AL FRENTE de los
    /// despachados pendientes de carga (era de los mas urgentes), para que la siguiente asignacion lo suba a otro vehiculo.
    /// </summary>
    /// <remarks>Tiempo O(f · m), espacio O(1). Deshacerla cuesta O(p) (se retira de la lista de pendientes).</remarks>
    /// <param name="folio">Folio del pedido.</param>
    /// <param name="motivo">Motivo (queda en la descripcion de la operacion y en la bitacora).</param>
    /// <returns>El pedido devuelto al almacen.</returns>
    /// <exception cref="ArgumentNullException">Si el motivo es <c>null</c>.</exception>
    /// <exception cref="ArgumentException">Si el motivo esta vacio.</exception>
    /// <exception cref="ClaveNoEncontradaException">Si el pedido no esta cargado en ningun vehiculo.</exception>
    /// <exception cref="ReglaDeNegocioException">Si esta cargado pero no EnRuta.</exception>
    /// <exception cref="DesbordamientoException">Si el historial de la auditoria esta lleno (no se ejecuta).</exception>
    public Pedido RegistrarEntregaFallida(long folio, string motivo)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(motivo);
        var operacion = new OperacionEntregaFallida(this, folio, motivo.Trim());
        _auditoria.Ejecutar(operacion);
        return operacion.Pedido!;
    }

    /// <summary>Termina la ruta de un vehiculo que ya no lleva pedidos: regresa a su base y vuelve a aceptar carga.</summary>
    /// <remarks>Tiempo O(1) promedio, espacio O(1).</remarks>
    /// <param name="placa">Placa del vehiculo.</param>
    /// <exception cref="ClaveNoEncontradaException">Si la placa no existe.</exception>
    /// <exception cref="ReglaDeNegocioException">Si el vehiculo esta en base o todavia lleva pedidos.</exception>
    /// <exception cref="DesbordamientoException">Si el historial de la auditoria esta lleno (no se ejecuta).</exception>
    public void FinalizarRuta(string placa) => _auditoria.Ejecutar(new OperacionFinalizarRuta(this, ObtenerVehiculo(placa)));

    /// <summary>Recorrido planificado del vehiculo en ruta.</summary>
    /// <remarks>Tiempo O(1) promedio, espacio O(1).</remarks>
    /// <param name="placa">Placa del vehiculo.</param>
    /// <returns>El recorrido calculado al iniciar la ruta.</returns>
    /// <exception cref="ClaveNoEncontradaException">Si la placa no existe.</exception>
    /// <exception cref="ReglaDeNegocioException">Si el vehiculo no esta en ruta.</exception>
    public RecorridoVehiculo RecorridoActual(string placa)
    {
        Vehiculo vehiculo = ObtenerVehiculo(placa);
        return _recorridos.IntentarObtener(vehiculo.Placa, out RecorridoVehiculo? recorrido)
            ? recorrido
            : throw new ReglaDeNegocioException($"El vehiculo {vehiculo.Placa} no esta en ruta: no tiene recorrido actual.");
    }

    /// <summary>Pedidos que el vehiculo lleva EnRuta (los que faltan por entregar); vacio si esta en base.</summary>
    /// <remarks>Tiempo O(m), espacio O(m).</remarks>
    /// <param name="placa">Placa del vehiculo.</param>
    /// <returns>Arreglo nuevo, en orden de carga.</returns>
    /// <exception cref="ClaveNoEncontradaException">Si la placa no existe.</exception>
    public Pedido[] PedidosEnRuta(string placa)
    {
        Vehiculo vehiculo = ObtenerVehiculo(placa);
        return vehiculo.Estado == EstadoVehiculo.EnRuta ? vehiculo.Pedidos() : Array.Empty<Pedido>();
    }

    /// <summary>Vehiculo por placa.</summary>
    /// <remarks>Tiempo O(1) promedio, espacio O(1).</remarks>
    /// <param name="placa">Placa.</param>
    /// <returns>El vehiculo.</returns>
    /// <exception cref="ArgumentNullException">Si la placa es <c>null</c>.</exception>
    /// <exception cref="ClaveNoEncontradaException">Si no existe.</exception>
    public Vehiculo ObtenerVehiculo(string placa)
    {
        ArgumentNullException.ThrowIfNull(placa);
        return _flota.Obtener(placa);
    }

    /// <summary>
    /// Vehiculo y pedido EnRuta con el folio indicado. Recorre la carga de la flota: O(f · m).
    /// </summary>
    /// <exception cref="ClaveNoEncontradaException">Si no esta cargado en ningun vehiculo.</exception>
    /// <exception cref="ReglaDeNegocioException">Si esta cargado pero el pedido o el vehiculo no estan en ruta.</exception>
    internal (Vehiculo Vehiculo, Pedido Pedido) LocalizarEnRuta(long folio)
    {
        foreach (Vehiculo vehiculo in _flota.Vehiculos())
        {
            if (vehiculo.IntentarObtenerPedido(folio, out Pedido? pedido))
            {
                if (vehiculo.Estado != EstadoVehiculo.EnRuta || pedido.Estado != EstadoPedido.EnRuta)
                {
                    throw new ReglaDeNegocioException(
                        $"El pedido {folio} esta {pedido.Estado} en el vehiculo {vehiculo.Placa} ({vehiculo.Estado}): solo se entregan pedidos EnRuta.");
                }

                return (vehiculo, pedido);
            }
        }

        throw new ClaveNoEncontradaException($"El pedido {folio} no esta cargado en ningun vehiculo de la flota.");
    }

    internal void GuardarRecorrido(string placa, RecorridoVehiculo recorrido) => _recorridos[placa] = recorrido;

    internal RecorridoVehiculo? QuitarRecorrido(string placa)
    {
        if (!_recorridos.IntentarObtener(placa, out RecorridoVehiculo? recorrido))
        {
            return null;
        }

        _recorridos.Eliminar(placa);
        return recorrido;
    }

    internal void SumarEntregados(int delta) => CantidadEntregados += delta;

    internal void SumarEntregasFallidas(int delta) => CantidadEntregasFallidas += delta;
}
