using System.Reflection;
using Logistica.Dominio.Entidades;
using Logistica.Estructuras.Lineales;
using Logistica.Servicios.Despacho;

namespace Logistica.Consola.Diagramas;

/// <summary>
/// Diagramas de clases por capa que se exportan con <c>--exportar-diagramas</c>. Los tipos de cada diagrama se eligen
/// por nombre (si uno se renombra, la exportacion falla) y todo su contenido se lee por reflexion. Estructuras y
/// Servicios se dividen en dos diagramas cada uno para que se puedan leer.
/// </summary>
public static class CatalogoDiagramasClases
{
    /// <summary>Archivos que se generan, en orden.</summary>
    public static readonly string[] Archivos =
    {
        "clases_estructuras_lineales.dot", "clases_estructuras_no_lineales.dot", "clases_excepciones.dot", "clases_dominio.dot",
        "clases_servicios_despacho.dot", "clases_servicios_flota.dot", "clases_web.dot", "clases_web_dtos.dot",
    };

    /// <summary>Genera todos los diagramas (incluido el de la capa web, que se carga desde su ensamblado compilado).</summary>
    /// <returns>Pares archivo y contenido DOT, en el orden de <see cref="Archivos"/>.</returns>
    /// <exception cref="FileNotFoundException">Si no se encuentra Logistica.Web.dll compilado.</exception>
    public static (string Archivo, string Contenido)[] Generar()
    {
        Assembly estructuras = typeof(ArregloDinamico<>).Assembly;
        Assembly dominio = typeof(Pedido).Assembly;
        Assembly servicios = typeof(ServicioDespacho).Assembly;
        string[] contenidos =
        {
            DiagramaClases.Generar("Estructuras: contratos y estructuras lineales", DiagramaClases.Tipos(
                estructuras, "ICola", "IPila", "IColaPrioridad", "ArregloDinamico", "ListaEnlazada", "NodoLista", "Pila", "ColaCircular", "ColaEnlazada", "ColaPrioridad")),
            DiagramaClases.Generar("Estructuras: tabla hash, arboles y grafo", DiagramaClases.Tipos(
                estructuras, "IDiccionario", "TablaHash", "NodoHash", "IFuncionDispersion", "DispersionFnv1a", "ArbolAvl", "NodoAvl", "ArbolBinarioBusqueda",
                "NodoAbb", "IGrafoLectura", "IGrafo", "GrafoPonderado", "AristaPonderada", "Dijkstra", "ResultadoDijkstra")),
            DiagramaClases.Generar("Excepciones de estructuras y de dominio", Unir(
                DiagramaClases.Tipos(estructuras, "EstructuraDatosException", "EstructuraVaciaException", "DesbordamientoException", "ClaveDuplicadaException",
                    "ClaveNoEncontradaException", "ElementoNoEncontradoException", "CaminoInexistenteException", "InvarianteVioladaException"),
                DiagramaClases.Tipos(dominio, "DominioException", "ReglaDeNegocioException", "TransicionEstadoInvalidaException")), horizontal: true),
            DiagramaClases.Generar("Dominio", DiagramaClases.Tipos(
                dominio, "Pedido", "Paquete", "Cliente", "Vehiculo", "NodoDistribucion", "ConexionVial", "ClavePrioridadDespacho", "TransicionesPedido",
                "EstadoPedido", "EstadoVehiculo", "Prioridad", "TipoNodo")),
            DiagramaClases.Generar("Servicios: recepcion, despacho y auditoria", DiagramaClases.Tipos(
                servicios, "IBufferRecepcion", "BufferRecepcionEstatico", "BufferRecepcionDinamico", "ServicioDespacho", "ServicioRegistroPedidos",
                "ServicioAuditoria", "IOperacionRevertible", "OperacionDespachar", "OperacionCancelarPedido", "OperacionCambiarEstado", "RegistroAuditoria", "IReloj")),
            DiagramaClases.Generar("Servicios: ruteo, carga y reparto", DiagramaClases.Tipos(
                servicios, "RedLogistica", "ServicioRuteo", "RutaEntrega", "RecorridoVehiculo", "TramoEntrega", "ServicioAsignacionCarga", "ResultadoAsignacion",
                "AsignacionPedido", "OperacionAsignarAVehiculo", "ServicioReparto", "OperacionIniciarRuta", "OperacionConfirmarEntrega",
                "OperacionEntregaFallida", "OperacionFinalizarRuta", "IOperacionRevertible")),
        };
        (string web, string dtos) = Web();
        contenidos = Unir(contenidos, new[] { web, dtos });
        var pares = new (string Archivo, string Contenido)[Archivos.Length];
        for (int i = 0; i < pares.Length; i++)
        {
            pares[i] = (Archivos[i], contenidos[i]);
        }

        return pares;
    }

    private static (string Web, string Dtos) Web()
    {
        using var cargador = new CargadorEnsambladoWeb();
        string web = DiagramaClases.Generar("Capa web: endpoints, sesion compartida y disposicion del mapa", DiagramaClases.Tipos(
            cargador.Ensamblado, "EndpointsDashboard", "EndpointsDespacho", "EndpointsAuditoria", "EndpointsRed", "EndpointsFlota", "EndpointsReparto",
            "EndpointsSesion", "ManejadorExcepciones", "SesionDemo", "EstadoSesion", "DisposicionRed", "PosicionNodo"), horizontal: true);
        string dtos = DiagramaClases.Generar("Capa web: DTOs principales (solo arreglos, sin estructuras propias)", DiagramaClases.Tipos(
            cargador.Ensamblado, "DespachoDto", "BufferDto", "EntradaMonticuloDto", "TrazaMonticuloDto", "RedDto", "NodoRedDto", "AristaRedDto",
            "ResultadoRutaDto", "PasoDijkstraDto", "EstadoDijkstraDto", "EntradaColaDto", "FlotaDto", "VehiculoFlotaDto", "PedidoDto"));
        return (web, dtos);
    }

    private static T[] Unir<T>(T[] a, T[] b)
    {
        var todos = new T[a.Length + b.Length];
        a.CopyTo(todos, 0);
        b.CopyTo(todos, a.Length);
        return todos;
    }
}
