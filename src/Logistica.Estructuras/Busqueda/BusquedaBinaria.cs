namespace Logistica.Estructuras.Busqueda;

/// <summary>
/// Busqueda binaria ITERATIVA sobre un arreglo ORDENADO de forma ascendente: en cada paso compara el
/// objetivo con el elemento central del intervalo [inicio, fin] y descarta la mitad que no puede contenerlo.
/// </summary>
/// <remarks>
/// <para>Tiempo O(log n) (a lo mas floor(log2 n) + 1 iteraciones); espacio O(1) (sin recursion).</para>
/// <para>
/// REQUISITO: <c>ordenados[0..contar)</c> debe estar ordenado ascendentemente con EL MISMO comparador que
/// se pasa aqui. Si se ordeno con otro criterio, el resultado no esta definido (puede no encontrar un valor
/// que si esta). La funcion no lo verifica porque costaria O(n).
/// </para>
/// <para>
/// El punto medio se calcula como <c>inicio + (fin - inicio) / 2</c> y no como <c>(inicio + fin) / 2</c>:
/// con arreglos de mas de 2^30 elementos la suma <c>inicio + fin</c> puede superar <c>int.MaxValue</c>,
/// desbordarse a un numero negativo y producir un indice invalido.
/// </para>
/// <para>
/// Con valores repetidos devuelve la PRIMERA aparicion (la de menor indice): al encontrar una coincidencia
/// sigue buscando en la mitad izquierda. Sigue siendo O(log n).
/// </para>
/// <para>No encontrado: devuelve -1 (convencion de busqueda por indice; ver <see cref="BusquedaSecuencial"/>).</para>
/// </remarks>
public static class BusquedaBinaria
{
    /// <summary>Devuelve el indice de la primera aparicion de <paramref name="objetivo"/> en <c>ordenados[0..contar)</c>.</summary>
    /// <remarks>Tiempo O(log n), con n = <paramref name="contar"/>; espacio O(1).</remarks>
    /// <typeparam name="T">Tipo de los elementos.</typeparam>
    /// <param name="ordenados">Arreglo ordenado ascendentemente con <paramref name="comparador"/>.</param>
    /// <param name="contar">Cuantas posiciones validas tiene el arreglo, desde 0; las posteriores se ignoran.</param>
    /// <param name="objetivo">Valor buscado.</param>
    /// <param name="comparador">
    /// Orden con el que se ordeno el arreglo. Si es <c>null</c>: <see cref="StringComparer.Ordinal"/> para
    /// <c>string</c> (igual que los arboles del proyecto) y <see cref="Comparer{T}.Default"/> para otros tipos.
    /// </param>
    /// <returns>Indice de la primera coincidencia, o -1 si no se encuentra.</returns>
    /// <exception cref="ArgumentNullException">Si <paramref name="ordenados"/> es <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Si <paramref name="contar"/> es negativo o mayor que <c>ordenados.Length</c>.</exception>
    public static int Buscar<T>(T[] ordenados, int contar, T objetivo, IComparer<T>? comparador = null)
    {
        ArgumentNullException.ThrowIfNull(ordenados);
        ArgumentOutOfRangeException.ThrowIfNegative(contar);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(contar, ordenados.Length);

        IComparer<T> orden = comparador ?? ComparadorPorDefecto<T>();
        int inicio = 0;
        int fin = contar - 1;
        int encontrado = -1;
        while (inicio <= fin)
        {
            int medio = inicio + ((fin - inicio) / 2);
            int comparacion = orden.Compare(ordenados[medio], objetivo);
            if (comparacion < 0)
            {
                inicio = medio + 1;
            }
            else if (comparacion > 0)
            {
                fin = medio - 1;
            }
            else
            {
                encontrado = medio;
                fin = medio - 1; // puede haber una aparicion anterior
            }
        }

        return encontrado;
    }

    private static IComparer<T> ComparadorPorDefecto<T>() =>
        typeof(T) == typeof(string) ? (IComparer<T>)(object)StringComparer.Ordinal : Comparer<T>.Default;
}
