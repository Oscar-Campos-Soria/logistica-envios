namespace Logistica.Estructuras.Ordenamiento;

/// <summary>
/// Comparador que ENCADENA varios criterios: compara con el primero y, solo si empatan, con el siguiente, y asi
/// sucesivamente (orden lexicografico). Ejemplo: primero por urgencia, luego por peso, luego por guia.
/// </summary>
/// <remarks>
/// Tiempo de <see cref="Compare"/>: O(k) en el peor caso, con k = numero de criterios (todos empatan); espacio O(k)
/// para el arreglo propio de criterios (copia defensiva del recibido).
/// </remarks>
/// <typeparam name="T">Tipo de los elementos.</typeparam>
public sealed class ComparadorCompuesto<T> : IComparer<T>
{
    private readonly IComparer<T>[] _criterios;

    /// <summary>Crea el comparador con los criterios en orden de importancia.</summary>
    /// <remarks>Tiempo O(k), espacio O(k).</remarks>
    /// <param name="criterios">Al menos un criterio; ninguno nulo. El arreglo se copia.</param>
    /// <exception cref="ArgumentNullException">Si el arreglo o algun criterio es <c>null</c>.</exception>
    /// <exception cref="ArgumentException">Si no se da ningun criterio.</exception>
    public ComparadorCompuesto(params IComparer<T>[] criterios)
    {
        ArgumentNullException.ThrowIfNull(criterios);
        if (criterios.Length == 0)
        {
            throw new ArgumentException("Se necesita al menos un criterio de comparacion.", nameof(criterios));
        }

        _criterios = new IComparer<T>[criterios.Length];
        for (int i = 0; i < criterios.Length; i++)
        {
            _criterios[i] = criterios[i] ?? throw new ArgumentNullException(nameof(criterios), $"El criterio {i} es null.");
        }
    }

    /// <summary>Numero de criterios encadenados.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public int CantidadCriterios => _criterios.Length;

    /// <summary>Resultado del primer criterio que no empata; 0 si todos empatan.</summary>
    /// <remarks>Tiempo O(k), espacio O(1).</remarks>
    /// <param name="x">Primer elemento.</param>
    /// <param name="y">Segundo elemento.</param>
    /// <returns>Negativo si x va antes, positivo si va despues, 0 si empatan en todos los criterios.</returns>
    public int Compare(T? x, T? y)
    {
        for (int i = 0; i < _criterios.Length; i++)
        {
            int resultado = _criterios[i].Compare(x, y);
            if (resultado != 0)
            {
                return resultado;
            }
        }

        return 0;
    }
}
