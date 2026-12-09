using System.Diagnostics.CodeAnalysis;
using Logistica.Dominio.Entidades;
using Logistica.Estructuras.Excepciones;
using Logistica.Estructuras.Lineales;
using Logistica.Estructuras.NoLineales.Hash;
using Logistica.Servicios.Auditoria;
using Logistica.Servicios.Composicion;
using Logistica.Servicios.Comun;
using Logistica.Servicios.Despacho;

namespace Logistica.Web.Sesion;

/// <summary>
/// Estado de una sesion de demostracion: el <see cref="SistemaLogistica"/> y el registro de TODOS los pedidos creados en
/// ella (en orden de alta y por folio), para contarlos por estado y mostrarlos en tablas.
/// </summary>
/// <remarks>No es seguro para hilos: <see cref="SesionDemo"/> serializa el acceso.</remarks>
public sealed class EstadoSesion
{
    /// <summary>Pedidos que se reciben y procesan al iniciar.</summary>
    public const int PedidosPrecargados = 30;

    /// <summary>Despachos que se ejecutan al iniciar (el ultimo se deshace).</summary>
    public const int DespachosPrecargados = 3;

    private readonly ArregloDinamico<Pedido> _pedidos = new();
    private readonly TablaHash<long, Pedido> _porFolio = new();
    private readonly TablaHash<string, Pedido> _porGuia = new();

    private EstadoSesion(SistemaLogistica sistema, int semilla, bool estatico)
    {
        Sistema = sistema;
        Semilla = semilla;
        TipoBuffer = estatico ? "estatico" : "dinamico";
    }

    /// <summary>Servicios de la sesion.</summary>
    public SistemaLogistica Sistema { get; }

    /// <summary>Semilla de los datos.</summary>
    public int Semilla { get; }

    /// <summary>"estatico" (ColaCircular de 50) o "dinamico" (ColaEnlazada).</summary>
    public string TipoBuffer { get; }

    /// <summary>
    /// Crea la sesion con los datos precargados: 30 pedidos recibidos y procesados, 3 despachados con la auditoria y el
    /// ultimo deshecho (igual que las secciones 1 a 3 de la demostracion de consola).
    /// </summary>
    /// <remarks>Tiempo O(p log p), con p = pedidos precargados.</remarks>
    /// <param name="semilla">Semilla.</param>
    /// <param name="estatico">Buffer estatico (true) o dinamico (false).</param>
    /// <returns>La sesion.</returns>
    public static EstadoSesion Crear(int semilla, bool estatico)
    {
        IBufferRecepcion<Pedido> buffer = estatico
            ? new BufferRecepcionEstatico<Pedido>(SistemaLogistica.CapacidadBufferEstatico)
            : new BufferRecepcionDinamico<Pedido>();
        var estado = new EstadoSesion(new SistemaLogistica(buffer, semilla, RelojSistema.Instancia), semilla, estatico);
        estado.GenerarPedidos(PedidosPrecargados);
        estado.Sistema.Despacho.ProcesarRecepcion();
        for (int i = 0; i < DespachosPrecargados; i++)
        {
            estado.Sistema.Auditoria.Ejecutar(new OperacionDespachar(estado.Sistema.Despacho));
        }

        estado.Sistema.Auditoria.Deshacer();
        return estado;
    }

    /// <summary>Genera y registra pedidos (catalogo + buffer). Si el buffer estatico se llena, los anteriores ya quedaron.</summary>
    /// <remarks>Tiempo O(k log n) para k pedidos.</remarks>
    /// <param name="cantidad">Cuantos.</param>
    /// <returns>Cuantos se registraron.</returns>
    /// <exception cref="Estructuras.Excepciones.DesbordamientoException">Si el buffer estatico se llena.</exception>
    public int GenerarPedidos(int cantidad)
    {
        Pedido[] nuevos = Sistema.Generador.GenerarPedidos(cantidad, Sistema.Clientes.Todos());
        foreach (Pedido pedido in nuevos)
        {
            Sistema.Registro.Registrar(pedido);
            Indexar(pedido);
        }

        return nuevos.Length;
    }

    /// <summary>Alta manual de un pedido (atomica, ver ServicioRegistroPedidos.RegistrarManual) y su registro en la sesion.</summary>
    /// <remarks>Tiempo O(k log n) por las k guias, espacio O(k).</remarks>
    /// <param name="clienteId">Id del cliente.</param>
    /// <param name="paquetes">Paquetes con peso y prioridad.</param>
    /// <returns>El pedido registrado.</returns>
    public Pedido RegistrarManual(int clienteId, PaqueteSolicitado[] paquetes)
    {
        Pedido pedido = Sistema.Registro.RegistrarManual(clienteId, paquetes);
        Indexar(pedido);
        return pedido;
    }

    /// <summary>Pedido al que pertenece una guia, si la sesion la registro.</summary>
    /// <remarks>Tiempo O(1) promedio, espacio O(1).</remarks>
    /// <param name="guia">Numero de guia.</param>
    /// <param name="pedido">El pedido si existe.</param>
    /// <returns><c>true</c> si existe.</returns>
    public bool IntentarObtenerPorGuia(string guia, [MaybeNullWhen(false)] out Pedido pedido) => _porGuia.IntentarObtener(guia, out pedido);

    private void Indexar(Pedido pedido)
    {
        _pedidos.Agregar(pedido);
        _porFolio.Agregar(pedido.Folio, pedido);
        foreach (Paquete paquete in pedido.Paquetes())
        {
            _porGuia.Agregar(paquete.NumeroGuia, pedido);
        }
    }

    /// <summary>Todos los pedidos creados en la sesion, en orden de alta.</summary>
    /// <remarks>Tiempo O(n), espacio O(n).</remarks>
    /// <returns>Arreglo nuevo.</returns>
    public Pedido[] Pedidos() => _pedidos.ACopiaArreglo();

    /// <summary>Pedido por folio.</summary>
    /// <remarks>Tiempo O(1) promedio.</remarks>
    /// <param name="folio">Folio.</param>
    /// <returns>El pedido.</returns>
    /// <exception cref="Estructuras.Excepciones.ClaveNoEncontradaException">Si el folio no existe en la sesion.</exception>
    public Pedido Pedido(long folio) =>
        _porFolio.IntentarObtener(folio, out Pedido? pedido) ? pedido : throw new ClaveNoEncontradaException($"No existe el pedido {folio} en esta sesion.");
}
