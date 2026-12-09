using System.Diagnostics;
using System.Globalization;

namespace Logistica.Consola.EntradaSalida;

/// <summary>Formatos de presentacion (numeros, tiempos y barras de texto). Solo presentacion, sin reglas de negocio.</summary>
public static class Formato
{
    /// <summary>Numero con hasta 2 decimales, cultura invariante.</summary>
    /// <param name="valor">Valor.</param>
    /// <returns>Texto.</returns>
    public static string Numero(double valor) => valor.ToString("0.##", CultureInfo.InvariantCulture);

    /// <summary>Microsegundos transcurridos entre dos marcas de <see cref="Stopwatch.GetTimestamp"/>.</summary>
    /// <param name="inicio">Marca inicial.</param>
    /// <param name="fin">Marca final.</param>
    /// <returns>Texto como "12.3 us".</returns>
    public static string Microsegundos(long inicio, long fin) =>
        Stopwatch.GetElapsedTime(inicio, fin).TotalMicroseconds.ToString("0.0", CultureInfo.InvariantCulture) + " us";

    /// <summary>Microsegundos ya medidos, con el mismo formato que <see cref="Microsegundos(long, long)"/>.</summary>
    /// <param name="microsegundos">Microsegundos.</param>
    /// <returns>Texto como "12.3 us".</returns>
    public static string Microsegundos(double microsegundos) => microsegundos.ToString("0.0", CultureInfo.InvariantCulture) + " us";

    /// <summary>Milisegundos transcurridos entre dos marcas de <see cref="Stopwatch.GetTimestamp"/>.</summary>
    /// <param name="inicio">Marca inicial.</param>
    /// <param name="fin">Marca final.</param>
    /// <returns>Texto como "4.56 ms".</returns>
    public static string Milisegundos(long inicio, long fin) =>
        Stopwatch.GetElapsedTime(inicio, fin).TotalMilliseconds.ToString("0.00", CultureInfo.InvariantCulture) + " ms";

    /// <summary>Barra de ocupacion de texto, p. ej. <c>[######----] 63%</c>.</summary>
    /// <param name="usado">Cantidad usada.</param>
    /// <param name="total">Cantidad total (mayor que 0).</param>
    /// <param name="ancho">Numero de casillas de la barra.</param>
    /// <returns>La barra.</returns>
    public static string Barra(double usado, double total, int ancho = 10)
    {
        double fraccion = total <= 0 ? 0 : Math.Clamp(usado / total, 0, 1);
        int llenas = (int)Math.Round(fraccion * ancho, MidpointRounding.AwayFromZero);
        return $"[{new string('#', llenas)}{new string('-', ancho - llenas)}] {Math.Round(fraccion * 100).ToString(CultureInfo.InvariantCulture)}%";
    }
}
