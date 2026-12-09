using System.Globalization;
using System.Text;
using Logistica.Dominio.Entidades;
using Logistica.Dominio.Enumeraciones;
using Logistica.Estructuras;
using Logistica.Estructuras.NoLineales.Arboles;
using Logistica.Estructuras.NoLineales.Hash;
using Logistica.Servicios.Ruteo;

namespace Logistica.Consola.Diagramas;

/// <summary>
/// Genera, desde los objetos reales del sistema, los diagramas DOT del reporte tecnico (opcion oculta
/// <c>--exportar-diagramas &lt;dir&gt;</c>): la red de ejemplo con la ruta minima, el AVL y la tabla hash de las trazas,
/// las maquinas de estados del pedido (leida de <see cref="TransicionesPedido"/>) y del vehiculo, y los diagramas de
/// clases por capa generados por reflexion (<see cref="CatalogoDiagramasClases"/>). Ademas escribe lo que obtiene el
/// programa en las pruebas de escritorio (<see cref="PruebasEscritorio"/>).
/// </summary>
public static class ExportadorDiagramas
{
    /// <summary>Archivos que escribe <see cref="Exportar"/>, en orden.</summary>
    public static readonly string[] Archivos = Unir(
        new[] { "red_logistica.dot", "avl_10_20_30_40_50_25.dot", "hash_12_guias.dot", "estados_pedido.dot", "estados_vehiculo.dot" },
        CatalogoDiagramasClases.Archivos);

    private const string Origen = "ALM-01";
    private const string Destino = "DOM-07";
    private const string Resaltado = "color=red, penwidth=2.5";

    /// <summary>Escribe los diagramas en <paramref name="directorio"/> (lo crea si no existe).</summary>
    /// <param name="directorio">Directorio de salida.</param>
    /// <returns>Rutas escritas, en el orden de <see cref="Archivos"/>, y al final la de <see cref="PruebasEscritorio.Archivo"/>.</returns>
    /// <exception cref="ArgumentException">Si el directorio esta vacio.</exception>
    /// <exception cref="IOException">Si no se puede escribir.</exception>
    public static string[] Exportar(string directorio)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directorio);
        Directory.CreateDirectory(directorio);
        (string Archivo, string Contenido)[] clases = CatalogoDiagramasClases.Generar();
        string[] contenidos = new string[Archivos.Length];
        string[] propios = { RedLogistica(), Avl(), Hash(), EstadosPedido(), EstadosVehiculo() };
        propios.CopyTo(contenidos, 0);
        for (int i = 0; i < clases.Length; i++)
        {
            contenidos[propios.Length + i] = clases[i].Contenido;
        }

        var rutas = new string[Archivos.Length + 1];
        for (int i = 0; i < Archivos.Length; i++)
        {
            rutas[i] = Path.Combine(directorio, Archivos[i]);
            File.WriteAllText(rutas[i], contenidos[i]);
        }

        rutas[^1] = Path.Combine(directorio, PruebasEscritorio.Archivo); // lo obtenido por el programa en las pruebas de escritorio
        File.WriteAllText(rutas[^1], PruebasEscritorio.Json());
        return rutas;
    }

    /// <summary>
    /// Red de ejemplo: calles de un solo sentido como flecha simple y de doble sentido como una arista bidireccional
    /// (peso en km); la ruta minima ALM-01 -&gt; DOM-07 de Dijkstra en rojo y el domicilio inaccesible en gris.
    /// </summary>
    /// <returns>El documento DOT.</returns>
    public static string RedLogistica()
    {
        RedLogistica red = RedEjemplo.Crear();
        NodoDistribucion[] camino = new ServicioRuteo(red).CalcularRuta(Origen, Destino).Camino;
        NodoDistribucion[] nodos = red.Nodos();
        var dot = new StringBuilder();
        dot.AppendLine("digraph \"Red logistica\" {");
        dot.AppendLine("  rankdir=TB;");
        dot.AppendLine("  node [fontname=\"Liberation Sans\", fontsize=10];");
        dot.AppendLine("  edge [fontname=\"Liberation Sans\", fontsize=9];");
        foreach (NodoDistribucion nodo in nodos)
        {
            dot.Append("  ").Append(ExportacionDot.Texto(nodo.Codigo)).Append(" [label=").Append(ExportacionDot.Texto(nodo.Codigo, nodo.Nombre))
                .Append(", ").Append(Estilo(nodo, EnCamino(camino, nodo.Codigo) >= 0)).AppendLine("];");
        }

        for (int i = 0; i < nodos.Length; i++)
        {
            foreach (string vecino in red.Grafo.Vecinos(nodos[i].Codigo))
            {
                AgregarCalle(dot, new DatosRed(red, nodos, camino), (i, vecino));
            }
        }

        return dot.AppendLine("}").ToString();
    }

    /// <summary>AVL final de la traza 10, 20, 30, 40, 50, 25.</summary>
    /// <returns>El documento DOT.</returns>
    public static string Avl()
    {
        var arbol = new ArbolAvl<int, int>();
        TrazaAvl.Insertar(arbol, PresentadorTrazas.ClavesAvlPorDefecto);
        return ExportacionDot.Arbol(arbol, "AVL 10, 20, 30, 40, 50, 25");
    }

    /// <summary>Tabla hash de la traza: 12 guias insertadas en 8 cubetas iniciales (quedan 16).</summary>
    /// <returns>El documento DOT.</returns>
    public static string Hash()
    {
        var tabla = new TablaHash<string, string>(PresentadorTrazas.CubetasTrazaHash);
        TrazaTablaHash.Insertar(tabla, PresentadorTrazas.GuiasDeTraza());
        return ExportacionDot.Cubetas(tabla, "Tabla hash, 12 guias");
    }

    /// <summary>Maquina de estados del pedido, leida de la matriz de transiciones del dominio.</summary>
    /// <returns>El documento DOT.</returns>
    /// <exception cref="InvalidOperationException">Si la matriz tiene una transicion sin etiqueta conocida.</exception>
    public static string EstadosPedido()
    {
        var dot = new StringBuilder();
        dot.AppendLine("digraph \"Estados del pedido\" {");
        dot.AppendLine("  rankdir=TB;");
        dot.AppendLine("  graph [nodesep=0.25, ranksep=0.35];");
        dot.AppendLine("  node [shape=box, style=\"rounded,filled\", fillcolor=\"#D6E8F5\", color=\"#0072B2\", fontname=\"Liberation Sans\", fontsize=10];");
        dot.AppendLine("  edge [fontname=\"Liberation Sans\", fontsize=9];");
        dot.AppendLine("  inicio [shape=point, width=0.16, color=black];");
        dot.AppendLine("  fin [shape=point, width=0.16, peripheries=2, color=black];");
        dot.AppendLine("  inicio -> \"Registrado\" [label=\"registrar pedido\"];");
        foreach (EstadoPedido estado in Enum.GetValues<EstadoPedido>())
        {
            if (TransicionesPedido.EsTerminal(estado))
            {
                dot.Append("  ").Append(ExportacionDot.Texto(estado.ToString())).AppendLine(" -> fin;");
            }

            foreach (EstadoPedido destino in TransicionesPedido.DestinosPermitidos(estado))
            {
                dot.Append("  ").Append(ExportacionDot.Texto(estado.ToString())).Append(" -> ").Append(ExportacionDot.Texto(destino.ToString()))
                    .Append(" [label=").Append(ExportacionDot.Texto(Accion(estado, destino))).AppendLine("];");
            }
        }

        return dot.AppendLine("}").ToString();
    }

    /// <summary>Estados del vehiculo: en base (acepta carga) y en ruta.</summary>
    /// <returns>El documento DOT.</returns>
    public static string EstadosVehiculo()
    {
        var dot = new StringBuilder();
        dot.AppendLine("digraph \"Estados del vehiculo\" {");
        dot.AppendLine("  rankdir=LR;");
        dot.AppendLine("  node [shape=box, style=\"rounded,filled\", fillcolor=\"#D6E8F5\", color=\"#0072B2\", fontname=\"Liberation Sans\", fontsize=10];");
        dot.AppendLine("  edge [fontname=\"Liberation Sans\", fontsize=9];");
        dot.AppendLine("  inicio [shape=point, width=0.16, color=black];");
        dot.Append("  inicio -> ").Append(ExportacionDot.Texto(nameof(EstadoVehiculo.EnBase))).AppendLine(";");
        dot.Append("  \"EnBase\" -> \"EnRuta\" [label=").Append(ExportacionDot.Texto("iniciar ruta", "[con al menos un pedido]")).AppendLine("];");
        dot.Append("  \"EnRuta\" -> \"EnBase\" [label=").Append(ExportacionDot.Texto("finalizar ruta", "[sin pedidos a bordo]")).AppendLine("];");
        return dot.AppendLine("}").ToString();
    }

    /// <summary>Etiqueta UML de una transicion: el evento y, debajo, su guarda (la condicion que el codigo comprueba).</summary>
    private static string[] Accion(EstadoPedido desde, EstadoPedido hacia) => (desde, hacia) switch
    {
        (EstadoPedido.Registrado, EstadoPedido.EnColaDespacho) => new[] { "procesar recepción", "[frente del buffer]" },
        (_, EstadoPedido.Cancelado) => new[] { "cancelar", "[sin despachar]" },
        (EstadoPedido.EnColaDespacho, EstadoPedido.Despachado) => new[] { "despachar", "[raíz del montículo]" },
        (EstadoPedido.Despachado, EstadoPedido.AsignadoAVehiculo) => new[] { "asignar best-fit", "[cabe en un vehículo]" },
        (EstadoPedido.Despachado, EstadoPedido.EnColaDespacho) => new[] { "deshacer despacho", "[pendiente de carga]" },
        (EstadoPedido.AsignadoAVehiculo, EstadoPedido.EnRuta) => new[] { "iniciar ruta", "[vehículo con carga]" },
        (EstadoPedido.AsignadoAVehiculo, EstadoPedido.Despachado) => new[] { "deshacer asignación", "[a bordo]" },
        (EstadoPedido.EnRuta, EstadoPedido.Entregado) => new[] { "confirmar entrega", "[a bordo]" },
        (EstadoPedido.EnRuta, EstadoPedido.Despachado) => new[] { "entrega fallida", "[con motivo]" },
        _ => throw new InvalidOperationException($"La transicion {desde} -> {hacia} no tiene etiqueta en el diagrama."),
    };

    private static string Estilo(NodoDistribucion nodo, bool enRuta)
    {
        if (nodo.Codigo == RedEjemplo.DomicilioInaccesible)
        {
            return "shape=ellipse, style=filled, fillcolor=gray80, fontcolor=gray40";
        }

        string forma = nodo.Tipo switch
        {
            TipoNodo.AlmacenCentral => "shape=box, style=filled, fillcolor=lightblue",
            TipoNodo.CentroAcopio => "shape=hexagon, style=filled, fillcolor=lightyellow",
            _ => "shape=ellipse",
        };
        return enRuta ? $"{forma}, {Resaltado}" : forma;
    }

    /// <summary>
    /// Una calle desde <c>nodos[calle.Indice]</c>. Las de doble sentido se escriben una sola vez, desde el nodo que
    /// aparece primero en la red; una calle es de la ruta si sus extremos son consecutivos en el camino (en cualquier sentido).
    /// </summary>
    private static void AgregarCalle(StringBuilder dot, DatosRed datos, (int Indice, string Vecino) calle)
    {
        (RedLogistica red, NodoDistribucion[] nodos, NodoDistribucion[] camino) = datos;
        string desde = nodos[calle.Indice].Codigo;
        string hasta = calle.Vecino;
        double peso = red.Grafo.ObtenerPeso(desde, hasta);
        bool dobleSentido = red.Grafo.ExisteArista(hasta, desde) && red.Grafo.ObtenerPeso(hasta, desde) == peso;
        if (dobleSentido && Array.FindIndex(nodos, n => n.Codigo == hasta) < calle.Indice)
        {
            return; // ya se escribio desde el otro extremo
        }

        int a = EnCamino(camino, desde);
        int b = EnCamino(camino, hasta);
        bool enRuta = a >= 0 && b >= 0 && (b == a + 1 || (dobleSentido && a == b + 1));
        dot.Append("  ").Append(ExportacionDot.Texto(desde)).Append(" -> ").Append(ExportacionDot.Texto(hasta))
            .Append(" [label=").Append(ExportacionDot.Texto(peso.ToString("0.##", CultureInfo.InvariantCulture)))
            .Append(dobleSentido ? ", dir=both" : string.Empty)
            .Append(enRuta ? ", " + Resaltado : string.Empty)
            .AppendLine("];");
    }

    /// <summary>Red, sus nodos en orden y el camino de la ruta minima.</summary>
    private readonly record struct DatosRed(RedLogistica Red, NodoDistribucion[] Nodos, NodoDistribucion[] Camino);

    private static int EnCamino(NodoDistribucion[] camino, string codigo) => Array.FindIndex(camino, n => n.Codigo == codigo);

    private static string[] Unir(string[] a, string[] b)
    {
        var todos = new string[a.Length + b.Length];
        a.CopyTo(todos, 0);
        b.CopyTo(todos, a.Length);
        return todos;
    }
}
