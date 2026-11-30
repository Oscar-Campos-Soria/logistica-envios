namespace Logistica.Estructuras.Ordenamiento;

/// <summary>Invierte otro comparador (orden descendente).</summary>
/// <remarks>
/// Se implementa como <c>base.Compare(y, x)</c> (intercambiando argumentos) y NO como <c>-base.Compare(x, y)</c>:
/// si el comparador base devolviera <see cref="int.MinValue"/>, negarlo desbordaria y seguiria siendo negativo.
/// Tiempo O(1) + el comparador base; espacio O(1).
/// </remarks>
/// <typeparam name="T">Tipo de los elementos.</typeparam>
public sealed class ComparadorInverso<T> : IComparer<T>
{
    private readonly IComparer<T> _base;

    /// <summary>Crea el inverso del comparador dado.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    /// <param name="comparadorBase">
    /// Comparador a invertir; si es <c>null</c>: <see cref="StringComparer.Ordinal"/> para <c>string</c> y
    /// <see cref="Comparer{T}.Default"/> para los demas tipos.
    /// </param>
    public ComparadorInverso(IComparer<T>? comparadorBase = null)
    {
        _base = comparadorBase ?? OrdenamientoComun.ComparadorPorDefecto<T>();
    }

    /// <summary>Devuelve <c>base.Compare(y, x)</c>.</summary>
    /// <remarks>Tiempo O(1) + el comparador base, espacio O(1).</remarks>
    /// <param name="x">Primer elemento.</param>
    /// <param name="y">Segundo elemento.</param>
    /// <returns>El resultado del comparador base con los argumentos intercambiados.</returns>
    public int Compare(T? x, T? y) => _base.Compare(y, x);
}
