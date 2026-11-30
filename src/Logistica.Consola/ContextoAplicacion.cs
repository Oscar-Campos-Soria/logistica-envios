using Logistica.Dominio.Entidades;
using Logistica.Servicios.AsignacionCarga;
using Logistica.Servicios.Auditoria;
using Logistica.Servicios.Catalogo;
using Logistica.Servicios.Clientes;
using Logistica.Servicios.Comun;
using Logistica.Servicios.Composicion;
using Logistica.Servicios.Despacho;
using Logistica.Servicios.Reparto;
using Logistica.Servicios.Ruteo;
using Logistica.Servicios.Simulacion;

namespace Logistica.Consola;

/// <summary>
/// Contexto de la consola: elige el buffer (estatico o dinamico) y delega la composicion de los servicios en
/// <see cref="SistemaLogistica"/> (compartida con la version web). Los menus y la demostracion reciben este contexto y
/// solo llaman a los servicios.
/// </summary>
/// <remarks>
/// <c>ServicioOrdenamientoLotes</c> no aparece aqui porque es una clase estatica sin estado: no hay nada que crear.
/// </remarks>
public sealed class ContextoAplicacion
{
    /// <summary>Capacidad del buffer estatico.</summary>
    public const int CapacidadBufferEstatico = SistemaLogistica.CapacidadBufferEstatico;

    /// <summary>Clientes que se generan al iniciar.</summary>
    public const int ClientesIniciales = SistemaLogistica.ClientesIniciales;

    /// <summary>Semilla por defecto (demo reproducible).</summary>
    public const int SemillaPorDefecto = SistemaLogistica.SemillaPorDefecto;

    /// <summary>Crea y conecta todos los servicios.</summary>
    /// <param name="tipoBuffer">Buffer de recepcion a usar.</param>
    /// <param name="semilla">Semilla del generador de datos.</param>
    /// <param name="reloj">Reloj; si es <c>null</c> se usa el del sistema.</param>
    public ContextoAplicacion(TipoBuffer tipoBuffer, int semilla = SemillaPorDefecto, IReloj? reloj = null)
    {
        TipoBuffer = tipoBuffer;
        IBufferRecepcion<Pedido> buffer = tipoBuffer == TipoBuffer.Estatico
            ? new BufferRecepcionEstatico<Pedido>(CapacidadBufferEstatico)
            : new BufferRecepcionDinamico<Pedido>();
        var sistema = new SistemaLogistica(buffer, semilla, reloj ?? RelojSistema.Instancia);
        Semilla = semilla;
        Reloj = sistema.Reloj;
        Auditoria = sistema.Auditoria;
        Despacho = sistema.Despacho;
        Catalogo = sistema.Catalogo;
        Registro = sistema.Registro;
        Red = sistema.Red;
        Ruteo = sistema.Ruteo;
        Flota = sistema.Flota;
        Asignacion = sistema.Asignacion;
        Reparto = sistema.Reparto;
        Generador = sistema.Generador;
        Clientes = sistema.Clientes;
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

    /// <summary>Reparto: salida a ruta, entregas (confirmadas o fallidas) y regreso a la base.</summary>
    public ServicioReparto Reparto { get; }

    /// <summary>Generador de datos ficticios.</summary>
    public GeneradorDatos Generador { get; }

    /// <summary>Directorio de clientes.</summary>
    public ServicioClientes Clientes { get; }

    /// <summary>Descripcion del buffer para mostrar.</summary>
    public string DescripcionBuffer => TipoBuffer == TipoBuffer.Estatico
        ? $"estatico (ColaCircular, capacidad {CapacidadBufferEstatico})"
        : "dinamico (ColaEnlazada, sin limite)";
}
