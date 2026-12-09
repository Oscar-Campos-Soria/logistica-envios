using System.Reflection;
using Logistica.Dominio.Entidades;
using Logistica.Estructuras.Lineales;
using Logistica.Servicios.Despacho;

namespace Logistica.Consola.Diagramas;

/// <summary>
/// Diagramas de clases por paquete que se exportan con <c>--exportar-diagramas</c>. Los tipos de cada diagrama se eligen
/// por nombre (si uno se renombra, la exportacion falla) y todo su contenido se lee por reflexion. Cada paquete se divide
/// en grupos de pocas clases para que el diagrama quepa al ancho de una pagina carta con letra legible.
/// </summary>
public static class CatalogoDiagramasClases
{
    private static readonly Grupo[] Grupos =
    {
        new("clases_estructuras_lineales.dot", "Estructuras: colas", Capa.Estructuras, true,
            "ICola", "ColaCircular", "ColaEnlazada", "IColaPrioridad", "ColaPrioridad"),
        new("clases_estructuras_pila_listas.dot", "Estructuras: pila, arreglo dinamico y lista doble", Capa.Estructuras, true,
            "IPila", "Pila", "ArregloDinamico", "ListaEnlazada", "NodoLista"),
        new("clases_estructuras_no_lineales.dot", "Estructuras: tabla hash", Capa.Estructuras, true,
            "IDiccionario", "TablaHash", "NodoHash", "IFuncionDispersion", "DispersionFnv1a"),
        new("clases_estructuras_arboles.dot", "Estructuras: arboles de busqueda", Capa.Estructuras, true,
            "IDiccionario", "ArbolAvl", "NodoAvl", "ArbolBinarioBusqueda", "NodoAbb"),
        new("clases_estructuras_grafo.dot", "Estructuras: grafo ponderado", Capa.Estructuras, false,
            "IGrafoLectura", "IGrafo", "GrafoPonderado", "AristaPonderada"),
        new("clases_estructuras_dijkstra.dot", "Estructuras: Dijkstra", Capa.Estructuras, false,
            "IGrafoLectura", "Dijkstra", "ResultadoDijkstra"),
        new("clases_excepciones.dot", "Excepciones de estructuras", Capa.Excepciones, true),
        new("clases_excepciones_dominio.dot", "Excepciones de dominio", Capa.Dominio, true,
            "DominioException", "ReglaDeNegocioException", "TransicionEstadoInvalidaException"),
        new("clases_dominio.dot", "Dominio: pedidos", Capa.Dominio, false,
            "Pedido", "Paquete", "Cliente", "ClavePrioridadDespacho", "Prioridad", "EstadoPedido", "TransicionesPedido"),
        new("clases_dominio_red.dot", "Dominio: red y flota", Capa.Dominio, false,
            "Vehiculo", "EstadoVehiculo", "NodoDistribucion", "TipoNodo", "ConexionVial"),
        new("clases_servicios_despacho.dot", "Servicios: recepcion y despacho", Capa.Servicios, false,
            "IBufferRecepcion", "BufferRecepcionEstatico", "BufferRecepcionDinamico", "ServicioDespacho", "ServicioRegistroPedidos", "IReloj"),
        new("clases_servicios_auditoria.dot", "Servicios: auditoria", Capa.Servicios, true,
            "ServicioAuditoria", "IOperacionRevertible", "OperacionDespachar", "OperacionCancelarPedido", "OperacionCambiarEstado", "RegistroAuditoria"),
        new("clases_servicios_flota.dot", "Servicios: ruteo", Capa.Servicios, false,
            "RedLogistica", "ServicioRuteo", "RutaEntrega", "RecorridoVehiculo", "TramoEntrega"),
        new("clases_servicios_carga.dot", "Servicios: flota y asignacion de carga", Capa.Servicios, false,
            "ServicioFlota", "ServicioAsignacionCarga", "ResultadoAsignacion", "AsignacionPedido", "OperacionAsignarAVehiculo", "IOperacionRevertible"),
        new("clases_servicios_reparto.dot", "Servicios: reparto", Capa.Servicios, false,
            "ServicioReparto", "IOperacionRevertible", "OperacionIniciarRuta", "OperacionConfirmarEntrega", "OperacionEntregaFallida",
            "OperacionFinalizarRuta"),
        new("clases_servicios_catalogo.dot", "Servicios: clientes y catalogo", Capa.Servicios, false,
            "ServicioClientes", "ServicioCatalogo", "ComparacionBusqueda", "MetricasCatalogo"),
        new("clases_web.dot", "Capa web: sesion compartida", Capa.Web, true,
            "EndpointsSesion", "ManejadorExcepciones", "SesionDemo", "EstadoSesion", "DisposicionRed", "PosicionNodo"),
        new("clases_web_endpoints.dot", "Capa web: endpoints de despacho, auditoria y pedidos", Capa.Web, true,
            "EndpointsDashboard", "EndpointsDespacho", "EndpointsAuditoria", "EndpointsPedidos", "SesionDemo"),
        new("clases_web_endpoints_red.dot", "Capa web: endpoints de red, flota, reparto y clientes", Capa.Web, true,
            "EndpointsRed", "EndpointsFlota", "EndpointsReparto", "EndpointsClientes", "SesionDemo"),
        new("clases_web_dtos.dot", "Capa web: DTOs de despacho y flota", Capa.Web, false,
            "DespachoDto", "BufferDto", "EntradaMonticuloDto", "TrazaMonticuloDto", "FlotaDto", "VehiculoFlotaDto", "PedidoDto"),
        new("clases_web_dtos_red.dot", "Capa web: DTOs de red y rutas", Capa.Web, false,
            "RedDto", "NodoRedDto", "AristaRedDto", "ResultadoRutaDto", "PasoDijkstraDto", "EstadoDijkstraDto", "EntradaColaDto"),
    };

    private static readonly string[] Excepciones =
    {
        "EstructuraDatosException", "EstructuraVaciaException", "DesbordamientoException", "ClaveDuplicadaException", "ClaveNoEncontradaException",
        "ElementoNoEncontradoException", "CaminoInexistenteException", "InvarianteVioladaException",
    };

    /// <summary>Capa de la que se leen los tipos de un diagrama.</summary>
    private enum Capa
    {
        Estructuras,
        Excepciones,
        Dominio,
        Servicios,
        Web,
    }

    /// <summary>Archivos que se generan, en orden.</summary>
    public static string[] Archivos => Array.ConvertAll(Grupos, g => g.Archivo);

    /// <summary>Genera todos los diagramas (incluidos los de la capa web, que se cargan desde su ensamblado compilado).</summary>
    /// <returns>Pares archivo y contenido DOT, en el orden de <see cref="Archivos"/>.</returns>
    /// <exception cref="FileNotFoundException">Si no se encuentra Logistica.Web.dll compilado.</exception>
    public static (string Archivo, string Contenido)[] Generar()
    {
        using var cargador = new CargadorEnsambladoWeb();
        var pares = new (string Archivo, string Contenido)[Grupos.Length];
        for (int i = 0; i < Grupos.Length; i++)
        {
            Grupo g = Grupos[i];
            pares[i] = (g.Archivo, DiagramaClases.Generar(g.Titulo, Tipos(g, cargador.Ensamblado), g.Horizontal));
        }

        return pares;
    }

    private static Type[] Tipos(Grupo grupo, Assembly web) => grupo.Capa switch
    {
        Capa.Estructuras => DiagramaClases.Tipos(typeof(ArregloDinamico<>).Assembly, grupo.Nombres),
        Capa.Dominio => DiagramaClases.Tipos(typeof(Pedido).Assembly, grupo.Nombres),
        Capa.Servicios => DiagramaClases.Tipos(typeof(ServicioDespacho).Assembly, grupo.Nombres),
        Capa.Web => DiagramaClases.Tipos(web, grupo.Nombres),
        _ => DiagramaClases.Tipos(typeof(ArregloDinamico<>).Assembly, Excepciones),
    };

    /// <summary>Un diagrama: archivo, titulo (nombre interno del grafo), capa, orientacion y tipos.</summary>
    private sealed record Grupo(string Archivo, string Titulo, Capa Capa, bool Horizontal, params string[] Nombres);
}
