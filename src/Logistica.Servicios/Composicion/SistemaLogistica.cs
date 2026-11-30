using Logistica.Dominio.Entidades;
using Logistica.Servicios.AsignacionCarga;
using Logistica.Servicios.Auditoria;
using Logistica.Servicios.Catalogo;
using Logistica.Servicios.Clientes;
using Logistica.Servicios.Comun;
using Logistica.Servicios.Despacho;
using Logistica.Servicios.Reparto;
using Logistica.Servicios.Ruteo;
using Logistica.Servicios.Simulacion;

namespace Logistica.Servicios.Composicion;

/// <summary>
/// Composicion completa de los servicios sobre un mismo estado: auditoria, despacho (con el buffer dado), catalogo,
/// registro, red de ejemplo y ruteo, flota de 3 vehiculos, asignacion, reparto, generador y clientes. La usan la
/// consola y la version web para no repetir el cableado.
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
        Registro = new ServicioRegistroPedidos(Despacho, Catalogo);
        Red = RedEjemplo.Crear();
        Ruteo = new ServicioRuteo(Red);
        Flota = new[]
        {
            new Vehiculo("VAN-150", 150, "ALM-01"),
            new Vehiculo("CAM-200", 200, "ALM-01"),
            new Vehiculo("CAM-300", 300, "ALM-01"),
        };
        Asignacion = new ServicioAsignacionCarga(Despacho, Flota, Auditoria);
        Reparto = new ServicioReparto(Despacho, Ruteo, Auditoria, Flota);
        Generador = new GeneradorDatos(semilla, Reloj);
        Clientes = new ServicioClientes();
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

    /// <summary>Flota de 3 vehiculos con base en ALM-01.</summary>
    public Vehiculo[] Flota { get; }

    /// <summary>Asignacion de carga best-fit.</summary>
    public ServicioAsignacionCarga Asignacion { get; }

    /// <summary>Reparto: salida a ruta, entregas y regreso a la base.</summary>
    public ServicioReparto Reparto { get; }

    /// <summary>Generador de datos ficticios.</summary>
    public GeneradorDatos Generador { get; }

    /// <summary>Directorio de clientes.</summary>
    public ServicioClientes Clientes { get; }
}
