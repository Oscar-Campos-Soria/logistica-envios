using System.Globalization;
using System.Text;
using Logistica.Estructuras.NoLineales.Arboles;
using Logistica.Estructuras.NoLineales.Hash;

namespace Logistica.Estructuras;

/// <summary>
/// Exporta estructuras al lenguaje DOT de Graphviz, desde sus nodos reales (para las figuras del reporte):
/// un <see cref="ArbolAvl{TClave, TValor}"/> con el factor de balance de cada nodo y las cubetas de una
/// <see cref="TablaHash{TClave, TValor}"/> con sus cadenas.
/// </summary>
/// <remarks>Tiempo O(n) para el arbol y O(n + m) para la tabla; espacio O(n) / O(n + m) del texto.</remarks>
public static class ExportacionDot
{
    /// <summary>Cadena DOT entre comillas; las lineas se unen con el salto <c>\n</c> de Graphviz.</summary>
    /// <param name="lineas">Lineas del texto (se escapan comillas y diagonales).</param>
    /// <returns>El literal DOT.</returns>
    public static string Texto(params string[] lineas)
    {
        ArgumentNullException.ThrowIfNull(lineas);
        var texto = new StringBuilder("\"");
        for (int i = 0; i < lineas.Length; i++)
        {
            texto.Append(i == 0 ? string.Empty : "\\n").Append(lineas[i].Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal));
        }

        return texto.Append('"').ToString();
    }

    /// <summary>
    /// Arbol de arriba hacia abajo: cada nodo con etiqueta <c>clave(fb)</c>. Si un nodo tiene un solo hijo se agrega un
    /// hijo invisible del otro lado, para que Graphviz conserve cual es el izquierdo y cual el derecho.
    /// </summary>
    /// <param name="arbol">Arbol.</param>
    /// <param name="nombre">Nombre del grafo.</param>
    /// <returns>El documento DOT.</returns>
    /// <exception cref="ArgumentNullException">Si algun argumento es <c>null</c>.</exception>
    public static string Arbol<TClave, TValor>(ArbolAvl<TClave, TValor> arbol, string nombre)
        where TClave : notnull
    {
        ArgumentNullException.ThrowIfNull(arbol);
        ArgumentNullException.ThrowIfNull(nombre);
        var dot = new StringBuilder();
        dot.Append("digraph ").Append(Texto(nombre)).AppendLine(" {");
        dot.AppendLine("  node [shape=ellipse, fontname=\"Liberation Sans\"];");
        dot.AppendLine("  edge [arrowhead=none];");
        if (arbol.Raiz is null)
        {
            dot.AppendLine("  vacio [shape=plaintext, label=\"(arbol vacio)\"];");
        }
        else
        {
            AgregarNodo(arbol.Raiz, dot);
        }

        return dot.Append('}').AppendLine().ToString();
    }

    /// <summary>Arreglo de cubetas (registro vertical) y, a la derecha de cada una, su cadena en orden.</summary>
    /// <param name="tabla">Tabla.</param>
    /// <param name="nombre">Nombre del grafo.</param>
    /// <returns>El documento DOT.</returns>
    /// <exception cref="ArgumentNullException">Si algun argumento es <c>null</c>.</exception>
    public static string Cubetas<TClave, TValor>(TablaHash<TClave, TValor> tabla, string nombre)
        where TClave : notnull
    {
        ArgumentNullException.ThrowIfNull(tabla);
        ArgumentNullException.ThrowIfNull(nombre);
        var dot = new StringBuilder();
        dot.Append("digraph ").Append(Texto(nombre)).AppendLine(" {");
        dot.AppendLine("  rankdir=LR;");
        dot.AppendLine("  node [fontname=\"Liberation Sans\"];");
        dot.Append("  cubetas [shape=record, label=\"");
        for (int i = 0; i < tabla.CantidadCubetas; i++)
        {
            string indice = i.ToString(CultureInfo.InvariantCulture);
            dot.Append(i == 0 ? string.Empty : "|").Append("<c").Append(indice).Append("> ").Append(indice)
                .Append(tabla.PrimeroDeCubeta(i) is null ? " " + VisualizacionCubetas.FinDeCadena : string.Empty);
        }

        dot.AppendLine("\"];");
        for (int i = 0; i < tabla.CantidadCubetas; i++)
        {
            string anterior = $"cubetas:c{i.ToString(CultureInfo.InvariantCulture)}";
            for (NodoHash<TClave, TValor>? nodo = tabla.PrimeroDeCubeta(i); nodo is not null; nodo = nodo.Siguiente)
            {
                string id = Texto(Convert.ToString(nodo.Clave, CultureInfo.InvariantCulture) ?? string.Empty);
                dot.Append("  ").Append(id).Append(" [label=").Append(id).AppendLine(", shape=box];");
                dot.Append("  ").Append(anterior).Append(" -> ").Append(id).AppendLine(";");
                anterior = id;
            }
        }

        return dot.Append('}').AppendLine().ToString();
    }

    private static void AgregarNodo<TClave, TValor>(NodoAvl<TClave, TValor> nodo, StringBuilder dot)
    {
        string clave = Convert.ToString(nodo.Clave, CultureInfo.InvariantCulture) ?? string.Empty;
        string fb = BalanceoAvl.FactorBalance(nodo).ToString(CultureInfo.InvariantCulture);
        dot.Append("  ").Append(Texto(clave)).Append(" [label=").Append(Texto($"{clave}({fb})")).AppendLine("];");
        bool unSoloHijo = (nodo.Izquierdo is null) != (nodo.Derecho is null);
        foreach ((NodoAvl<TClave, TValor>? hijo, string lado) in new[] { (nodo.Izquierdo, "izq"), (nodo.Derecho, "der") })
        {
            if (hijo is not null)
            {
                dot.Append("  ").Append(Texto(clave)).Append(" -> ")
                    .Append(Texto(Convert.ToString(hijo.Clave, CultureInfo.InvariantCulture) ?? string.Empty)).AppendLine(";");
                AgregarNodo(hijo, dot);
            }
            else if (unSoloHijo)
            {
                string nulo = Texto($"nulo_{clave}_{lado}");
                dot.Append("  ").Append(nulo).AppendLine(" [style=invis, label=\"\"];");
                dot.Append("  ").Append(Texto(clave)).Append(" -> ").Append(nulo).AppendLine(" [style=invis];");
            }
        }
    }
}
