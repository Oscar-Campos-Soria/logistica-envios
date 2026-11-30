namespace Logistica.Estructuras.Ordenamiento;

/// <summary>
/// Ordenamiento por insercion: recorre el rango y desplaza cada elemento hacia la izquierda hasta su lugar
/// entre los ya ordenados (como ordenar cartas en la mano).
/// </summary>
/// <remarks>
/// <para>
/// Tiempo: mejor caso O(n) (ya ordenado: una comparacion por elemento), promedio y peor O(n^2) (inverso:
/// n(n-1)/2 comparaciones). Espacio O(1). ESTABLE: solo desplaza elementos estrictamente mayores, asi que
/// los iguales conservan su orden relativo.
/// </para>
/// <para>
/// SOLO para n pequeno: con n &lt;= 16 su bajo costo constante (sin recursion ni llamadas extra) le gana a los
/// algoritmos O(n log n), por eso <see cref="QuickSort"/> y <see cref="MergeSort"/> lo usan para los subarreglos
/// chicos. En el benchmark sirve como LINEA BASE cuadratica; para n grande es inaceptable (100,000 elementos
/// en orden inverso = ~5,000 millones de comparaciones).
/// </para>
/// </remarks>
public static class InsercionSort
{
    /// <summary>Ordena ascendentemente el rango CERRADO <c>datos[inicio..fin]</c> (ambos incluidos).</summary>
    /// <remarks>Tiempo O(n^2) peor y promedio, O(n) mejor, con n = fin - inicio + 1; espacio O(1); estable.</remarks>
    /// <typeparam name="T">Tipo de los elementos.</typeparam>
    /// <param name="datos">Arreglo a ordenar en su lugar.</param>
    /// <param name="inicio">Primera posicion del rango.</param>
    /// <param name="fin">Ultima posicion del rango (inclusiva); <c>fin = inicio - 1</c> representa un rango vacio.</param>
    /// <param name="comparador">Orden a aplicar.</param>
    /// <exception cref="ArgumentNullException">Si <paramref name="datos"/> o <paramref name="comparador"/> es <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Si el rango no cabe en el arreglo.</exception>
    public static void Ordenar<T>(T[] datos, int inicio, int fin, IComparer<T> comparador)
    {
        ArgumentNullException.ThrowIfNull(datos);
        ArgumentNullException.ThrowIfNull(comparador);
        ArgumentOutOfRangeException.ThrowIfNegative(inicio);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(inicio, datos.Length);
        ArgumentOutOfRangeException.ThrowIfLessThan(fin, inicio - 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(fin, datos.Length);

        OrdenarSinValidar(datos, inicio, fin, comparador);
    }

    /// <summary>Version interna sin validacion, para los subarreglos de QuickSort y MergeSort.</summary>
    internal static void OrdenarSinValidar<T>(T[] datos, int inicio, int fin, IComparer<T> comparador)
    {
        for (int i = inicio + 1; i <= fin; i++)
        {
            T actual = datos[i];
            int j = i - 1;
            while (j >= inicio && comparador.Compare(datos[j], actual) > 0)
            {
                datos[j + 1] = datos[j];
                j--;
            }

            datos[j + 1] = actual;
        }
    }
}
