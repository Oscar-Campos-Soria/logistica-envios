using Logistica.Dominio.Entidades;
using Logistica.Dominio.Enumeraciones;
using Logistica.Estructuras.NoLineales;
using Logistica.Servicios.AsignacionCarga;
using Logistica.Servicios.Auditoria;
using Logistica.Servicios.Catalogo;
using Logistica.Servicios.Clientes;
using Logistica.Servicios.Comun;
using Logistica.Servicios.Despacho;
using Logistica.Servicios.Flota;
using Logistica.Servicios.Reparto;
using Logistica.Servicios.Ruteo;
using Logistica.Servicios.Simulacion;

namespace Logistica.Servicios.Composicion;

/// <summary>
/// Composicion completa de los servicios sobre un mismo estado: auditoria, despacho (con el buffer dado), catalogo,
/// registro, red de ejemplo y ruteo, flota (3 vehiculos iniciales, compartida por la asignacion y el reparto),
/// asignacion, reparto, generador y clientes. La usan la consola y la version web para no repetir el cableado.
/// </summary>
public sealed class SistemaLogistica
{
    /// <summary>Capacidad del buffer estatico de las aplicaciones.</summary>
    public const int CapacidadBufferEstatico = 50;

    /// <summary>Clientes que se generan al iniciar.</summary>
    public const int ClientesIniciales = 22;

    /// <summary>Semilla por defecto: con ella los datos son reproducibles.</summary>
    public const int SemillaPorDefecto = 20261129;

    /// <summary>Crea todos los servicios.</summary>
    /// <remarks>Tiempo O(V + E + c), con c = clientes iniciales; espacio igual.</remarks>
    /// <param name="buffer">Buffer de recepcion (estatico o dinamico).</param>
    /// <param name="semilla">Semilla del generador de datos.</param>
    /// <param name="reloj">Reloj de los servicios.</param>
    /// <exception cref="ArgumentNullException">Si el buffer o el reloj son <c>null</c>.</exception>
    public SistemaLogistica(IBufferRecepcion<Pedido> buffer, int semilla, IReloj reloj)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        Semilla = semilla;
        Reloj = reloj ?? throw new ArgumentNullException(nameof(reloj));
        Auditoria = new ServicioAuditoria(Reloj);
        Despacho = new ServicioDespacho(buffer, Reloj);
        Catalogo = new ServicioCatalogo();
        Red = RedEjemplo.Crear();
        Ruteo = new ServicioRuteo(Red);
        Vehiculos = new ServicioFlota(
            new[] { new Vehiculo("VAN-150", 150, "ALM-01"), new Vehiculo("CAM-200", 200, "ALM-01"), new Vehiculo("CAM-300", 300, "ALM-01") },
            Red);
        Asignacion = new ServicioAsignacionCarga(Despacho, Vehiculos, Auditoria);
        Reparto = new ServicioReparto(Despacho, Ruteo, Auditoria, Vehiculos);
        Generador = new GeneradorDatos(semilla, Reloj);
        Clientes = new ServicioClientes(Red, PedidosActivosDe);
        Registro = new ServicioRegistroPedidos(Despacho, Catalogo, Generador, Clientes);
        foreach (Cliente cliente in Generador.GenerarClientes(ClientesIniciales))
        {
            Clientes.Registrar(cliente);
        }
    }

    /// <summary>Semilla de los datos.</summary>
    public int Semilla { get; }

    /// <summary>Reloj de los servicios.</summary>
    public IReloj Reloj { get; }

    /// <summary>Auditoria con deshacer/rehacer.</summary>
    public ServicioAuditoria Auditoria { get; }

    /// <summary>Recepcion y despacho priorizado.</summary>
    public ServicioDespacho Despacho { get; }

    /// <summary>Catalogo de guias.</summary>
    public ServicioCatalogo Catalogo { get; }

    /// <summary>Registro atomico de pedidos (catalogo + buffer).</summary>
    public ServicioRegistroPedidos Registro { get; }

    /// <summary>Red logistica de ejemplo.</summary>
    public RedLogistica Red { get; }

    /// <summary>Rutas y recorridos.</summary>
    public ServicioRuteo Ruteo { get; }

    /// <summary>Flota compartida: altas, bajas y consultas de vehiculos.</summary>
    public ServicioFlota Vehiculos { get; }

    /// <summary>Vehiculos vigentes en orden de alta (copia); al iniciar, 3 con base en ALM-01.</summary>
    public Vehiculo[] Flota => Vehiculos.Vehiculos();

    /// <summary>Asignacion de carga best-fit.</summary>
    public ServicioAsignacionCarga Asignacion { get; }

    /// <summary>Reparto: salida a ruta, entregas y regreso a la base.</summary>
    public ServicioReparto Reparto { get; }

    /// <summary>Generador de datos ficticios.</summary>
    public GeneradorDatos Generador { get; }

    /// <summary>Directorio de clientes.</summary>
    public ServicioClientes Clientes { get; }

    /// <summary>
    /// Pedidos activos (ni Entregados ni Cancelados) de un cliente, contados sobre las estructuras vivas: buffer,
    /// monticulo (sin los cancelados que esperan descarte), pendientes de carga y la carga de cada vehiculo. No se lleva
    /// un registro aparte de todos los pedidos para no retener los terminados (ver EstabilidadMemoriaTests).
    /// </summary>
    /// <remarks>Tiempo O(p), con p = pedidos vivos en el sistema; espacio O(p) de las copias.</remarks>
    private int PedidosActivosDe(int clienteId)
    {
        int activos = Contar(Despacho.VistaBuffer().Elementos, clienteId) + Contar(Despacho.PendientesDeCarga(), clienteId);
        foreach (EntradaMonticulo<Pedido, ClavePrioridadDespacho> entrada in Despacho.Monticulo())
        {
            activos += Es(entrada.Elemento, clienteId) ? 1 : 0;
        }

        foreach (Vehiculo vehiculo in Vehiculos.Vehiculos())
        {
            activos += Contar(vehiculo.Pedidos(), clienteId);
        }

        return activos;
    }

    private static int Contar(Pedido[] pedidos, int clienteId)
    {
        int cuantos = 0;
        foreach (Pedido pedido in pedidos)
        {
            cuantos += Es(pedido, clienteId) ? 1 : 0;
        }

        return cuantos;
    }

    private static bool Es(Pedido pedido, int clienteId) =>
        pedido.Cliente.Id == clienteId && pedido.Estado is not (EstadoPedido.Entregado or EstadoPedido.Cancelado);
}
