using System.Globalization;
using System.Text;

namespace Logistica.Estructuras.NoLineales.Grafos.Algoritmos;

/// <summary>
/// Presentacion de la traza de Dijkstra como tabla de texto alineada (paso | extraido | dist | relajaciones). Separada de
/// <see cref="ResultadoDijkstra{T}"/> para que el resultado solo responda consultas y el formato pueda cambiar por su cuenta.
/// </summary>
/// <remarks>Tiempo O(V + E), espacio O(V + E) del texto.</remarks>
internal static class FormatoTrazaDijkstra
{
    private const string Paso = "Paso";
    private const string Extraido = "Extraido";
    private const string Dist = "Dist";
    private const string Relajaciones = "Relajaciones";

    /// <summary>Tabla completa: titulo, encabezado, separador, una fila por paso y el total de entradas descartadas.</summary>
    public static string Formatear<T>(T origen, PasoDijkstra<T>[] traza, int entradasDescartadas)
        where T : notnull
    {
        var pasos = new string[traza.Length];
        var extraidos = new string[traza.Length];
        var distancias = new string[traza.Length];
        var relajaciones = new string[traza.Length];
        for (int i = 0; i < traza.Length; i++)
        {
            pasos[i] = traza[i].NumeroPaso.ToString(CultureInfo.InvariantCulture);
            extraidos[i] = traza[i].VerticeExtraido.ToString() ?? string.Empty;
            distancias[i] = Numero(traza[i].DistanciaExtraida);
            relajaciones[i] = DescribirRelajaciones(traza[i].Relajaciones);
        }

        int anchoPaso = Ancho(Paso, pasos);
        int anchoExtraido = Ancho(Extraido, extraidos);
        int anchoDist = Ancho(Dist, distancias);

        var texto = new StringBuilder();
        texto.Append("Dijkstra desde '").Append(origen).AppendLine("'");
        AgregarFila(texto, (anchoPaso, anchoExtraido, anchoDist), Paso, Extraido, Dist, Relajaciones);
        texto.Append('-', anchoPaso).Append("-+-")
            .Append('-', anchoExtraido).Append("-+-")
            .Append('-', anchoDist).Append("-+-")
            .Append('-', Relajaciones.Length).AppendLine();
        for (int i = 0; i < traza.Length; i++)
        {
            AgregarFila(texto, (anchoPaso, anchoExtraido, anchoDist), pasos[i], extraidos[i], distancias[i], relajaciones[i]);
        }

        texto.Append("Entradas obsoletas descartadas (eliminacion perezosa): ")
            .Append(entradasDescartadas.ToString(CultureInfo.InvariantCulture));
        return texto.ToString();
    }

    /// <summary><c>vecino: anterior -&gt; candidata (mejora|no)</c> separadas por "; ".</summary>
    private static string DescribirRelajaciones<T>(RelajacionDijkstra<T>[] relajaciones)
        where T : notnull
    {
        if (relajaciones.Length == 0)
        {
            return "(sin vecinos por visitar)";
        }

        var texto = new StringBuilder();
        for (int i = 0; i < relajaciones.Length; i++)
        {
            RelajacionDijkstra<T> r = relajaciones[i];
            if (i > 0)
            {
                texto.Append("; ");
            }

            texto.Append(r.Vecino).Append(": ")
                .Append(Numero(r.DistanciaAnterior)).Append(" -> ")
                .Append(Numero(r.DistanciaNueva))
                .Append(r.Mejoro ? " (mejora)" : " (no)");
        }

        return texto.ToString();
    }

    /// <summary>Fila alineada (celdas: paso, extraido, dist, relajaciones): paso y distancia a la derecha, vertice a la izquierda y relajaciones sin rellenar.</summary>
    private static void AgregarFila(StringBuilder texto, (int Paso, int Extraido, int Dist) anchos, params string[] celdas)
    {
        texto.Append(celdas[0].PadLeft(anchos.Paso)).Append(" | ")
            .Append(celdas[1].PadRight(anchos.Extraido)).Append(" | ")
            .Append(celdas[2].PadLeft(anchos.Dist)).Append(" | ")
            .AppendLine(celdas[3]);
    }

    private static int Ancho(string encabezado, string[] celdas)
    {
        int ancho = encabezado.Length;
        foreach (string celda in celdas)
        {
            ancho = Math.Max(ancho, celda.Length);
        }

        return ancho;
    }

    private static string Numero(double valor) =>
        double.IsPositiveInfinity(valor) ? "inf" : valor.ToString("0.##", CultureInfo.InvariantCulture);
}
