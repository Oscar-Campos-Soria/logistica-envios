using System.Globalization;
using System.Text;

namespace Logistica.Estructuras.NoLineales.Hash;

/// <summary>Texto de <see cref="TablaHash{TClave, TValor}.VisualizarCubetas"/>, separado de la tabla (que solo almacena).</summary>
/// <remarks>Tiempo O(n + m), espacio O(n + m) del texto.</remarks>
internal static class VisualizacionCubetas
{
    /// <summary>Simbolo de fin de cadena (conjunto vacio, U+2205).</summary>
    public const string FinDeCadena = "∅";

    public static string Formatear<TClave, TValor>(TablaHash<TClave, TValor> tabla, int maxCubetas)
        where TClave : notnull
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxCubetas);
        int m = tabla.CantidadCubetas;
        int digitos = (m - 1).ToString(CultureInfo.InvariantCulture).Length;
        var texto = new StringBuilder();
        texto.Append("Tabla hash: n = ").Append(tabla.Contar.ToString(CultureInfo.InvariantCulture))
            .Append(", m = ").Append(m.ToString(CultureInfo.InvariantCulture))
            .Append(", factor de carga = ").Append(tabla.FactorCarga.ToString("0.##", CultureInfo.InvariantCulture))
            .Append(", cadena maxima = ").Append(tabla.LongitudMaximaCadena.ToString(CultureInfo.InvariantCulture))
            .Append(", rehashes = ").Append(tabla.TotalRehashes.ToString(CultureInfo.InvariantCulture));
        int mostradas = Math.Min(m, maxCubetas);
        for (int i = 0; i < mostradas; i++)
        {
            texto.AppendLine().Append('[').Append(i.ToString(CultureInfo.InvariantCulture).PadLeft(digitos)).Append("] ");
            for (NodoHash<TClave, TValor>? nodo = tabla.PrimeroDeCubeta(i); nodo is not null; nodo = nodo.Siguiente)
            {
                texto.Append(Convert.ToString(nodo.Clave, CultureInfo.InvariantCulture)).Append(" -> ");
            }

            texto.Append(FinDeCadena);
        }

        if (m > mostradas)
        {
            texto.AppendLine().Append("... (").Append((m - mostradas).ToString(CultureInfo.InvariantCulture)).Append(" cubetas mas sin mostrar)");
        }

        return texto.ToString();
    }
}
