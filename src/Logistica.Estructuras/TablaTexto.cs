using System.Text;

namespace Logistica.Estructuras;

/// <summary>Tabla de texto con columnas alineadas y separadas por <c>" | "</c> (formato de las trazas).</summary>
/// <remarks>Tiempo O(f · c), espacio O(f · c) del texto, con f filas y c columnas.</remarks>
internal static class TablaTexto
{
    /// <summary>Encabezado, separador y una linea por fila; la ultima columna no se rellena.</summary>
    /// <param name="encabezados">Titulos de las columnas.</param>
    /// <param name="filas">Celdas por fila (mismo numero de columnas que el encabezado).</param>
    /// <param name="alinearDerecha">Por columna: <c>true</c> para numeros.</param>
    public static string Formatear(string[] encabezados, string[][] filas, bool[] alinearDerecha)
    {
        var anchos = new int[encabezados.Length];
        for (int c = 0; c < encabezados.Length; c++)
        {
            anchos[c] = encabezados[c].Length;
            foreach (string[] fila in filas)
            {
                anchos[c] = Math.Max(anchos[c], fila[c].Length);
            }
        }

        var texto = new StringBuilder();
        AgregarFila(texto, encabezados, anchos, alinearDerecha);
        texto.AppendLine();
        for (int c = 0; c < anchos.Length; c++)
        {
            texto.Append(c == 0 ? string.Empty : "-+-").Append('-', anchos[c]);
        }

        foreach (string[] fila in filas)
        {
            texto.AppendLine();
            AgregarFila(texto, fila, anchos, alinearDerecha);
        }

        return texto.ToString();
    }

    private static void AgregarFila(StringBuilder texto, string[] celdas, int[] anchos, bool[] alinearDerecha)
    {
        for (int c = 0; c < celdas.Length; c++)
        {
            bool ultima = c == celdas.Length - 1;
            string celda = alinearDerecha[c] ? celdas[c].PadLeft(anchos[c]) : ultima ? celdas[c] : celdas[c].PadRight(anchos[c]);
            texto.Append(c == 0 ? string.Empty : " | ").Append(celda);
        }

    }
}
