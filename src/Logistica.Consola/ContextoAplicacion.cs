using Logistica.Dominio.Entidades;
using Logistica.Servicios.AsignacionCarga;
using Logistica.Servicios.Auditoria;
using Logistica.Servicios.Catalogo;
using Logistica.Servicios.Clientes;
using Logistica.Servicios.Comun;
using Logistica.Servicios.Despacho;
using Logistica.Servicios.Ruteo;
using Logistica.Servicios.Simulacion;

namespace Logistica.Consola;

/// <summary>Tipo de buffer de recepcion elegido al iniciar.</summary>
public enum TipoBuffer
{
    /// <summary>ColaCircular de capacidad fija (con contrapresion).</summary>
    Estatico = 1,

    /// <summary>ColaEnlazada sin limite.</summary>
    Dinamico = 2,
}

/// <summary>
/// RAIZ DE COMPOSICION: el unico lugar donde se crean y conectan todos los servicios (inyeccion de dependencias a
/// mano, sin contenedor). Los menus y la demostracion reciben este contexto y solo llaman a los servicios.
/// </summary>
/// <remarks>
/// <c>ServicioOrdenamientoLotes</c> no aparece aqui porque es una clase estatica sin estado: no hay nada que crear.
/// </remarks>
public sealed class ContextoAplicacion
{
    /// <summary>Capacidad del buffer estatico.</summary>
    public const int CapacidadBufferEstatico = 50;

    /// <summary>Clientes que se generan al iniciar.</summary>
    public const int ClientesIniciales = 22;

    /// <summary>Semilla por defecto (demo reproducible).</summary>
    public const int SemillaPorDefecto = 20261129;

    /// <summary>Crea y conecta todos los servicios.</summary>
    /// <param name="tipoBuffer">Buffer de recepcion a usar.</param>
    /// <param name="semilla">Semilla del generador de datos.</param>
    /// <param name="reloj">Reloj; si es <c>null</c> se usa el del sistema.</param>
    public ContextoAplicacion(TipoBuffer tipoBuffer, int semilla = SemillaPorDefecto, IReloj? reloj = null)
    {
        TipoBuffer = tipoBuffer;
        Semilla = semilla;
        Reloj = reloj ?? RelojSistema.Instancia;
        Auditoria = new ServicioAuditoria(Reloj);
        IBufferRecepcion<Pedido> buffer = tipoBuffer == TipoBuffer.Estatico
            ? new BufferRecepcionEstatico<Pedido>(CapacidadBufferEstatico)
            : new BufferRecepcionDinamico<Pedido>();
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
        Generador = new GeneradorDatos(semilla, Reloj);
        Clientes = new ServicioClientes();
        foreach (Cliente cliente in Generador.GenerarClientes(ClientesIniciales))
        {
            Clientes.Registrar(cliente);
        }
    }

    /// <summary>Tipo de buffer elegido.</summary>
    public TipoBuffer TipoBuffer { get; }

    /// <summary>Semilla del generador.</summary>
    public int Semilla { get; }

    /// <summary>Reloj compartido.</summary>
    public IReloj Reloj { get; }

    /// <summary>Auditoria (deshacer/rehacer y bitacora).</summary>
    public ServicioAuditoria Auditoria { get; }

    /// <summary>Despacho priorizado.</summary>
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

    /// <summary>Generador de datos ficticios.</summary>
    public GeneradorDatos Generador { get; }

    /// <summary>Directorio de clientes.</summary>
    public ServicioClientes Clientes { get; }

    /// <summary>Descripcion del buffer para mostrar.</summary>
    public string DescripcionBuffer => TipoBuffer == TipoBuffer.Estatico
        ? $"estatico (ColaCircular, capacidad {CapacidadBufferEstatico})"
        : "dinamico (ColaEnlazada, sin limite)";
}
