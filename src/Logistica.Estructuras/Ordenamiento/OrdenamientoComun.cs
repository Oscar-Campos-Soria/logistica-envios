namespace Logistica.Estructuras.Ordenamiento;

/// <summary>Utilidades compartidas por los algoritmos de ordenamiento (validacion, comparador por defecto, intercambio).</summary>
internal static class OrdenamientoComun
{
    /// <summary>
    /// Comparador por defecto: <see cref="StringComparer.Ordinal"/> para <c>string</c> (orden por codigo de caracter,
    /// independiente de la cultura, igual que los arboles y la busqueda binaria del proyecto) y
    /// <see cref="Comparer{T}.Default"/> para cualquier otro tipo.
    /// </summary>
    public static IComparer<T> ComparadorPorDefecto<T>() =>
        typeof(T) == typeof(string) ? (IComparer<T>)(object)StringComparer.Ordinal : Comparer<T>.Default;

    /// <summary>Valida <c>datos</c> no nulo y <c>contar</c> en [0, datos.Length].</summary>
    public static void Validar<T>(T[] datos, int contar)
    {
        ArgumentNullException.ThrowIfNull(datos);
        ArgumentOutOfRangeException.ThrowIfNegative(contar);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(contar, datos.Length);
    }

    /// <summary>Intercambia dos posiciones. O(1).</summary>
    public static void Intercambiar<T>(T[] datos, int i, int j)
    {
        (datos[i], datos[j]) = (datos[j], datos[i]);
    }
}
