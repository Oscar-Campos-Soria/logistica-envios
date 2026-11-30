namespace Logistica.Estructuras.Busqueda;

/// <summary>
/// Busqueda secuencial (lineal): recorre el arreglo desde la posicion 0 y se detiene en la primera
/// coincidencia. No requiere que los datos esten ordenados.
/// </summary>
/// <remarks>
/// <para>Tiempo O(n) peor caso y promedio (O(1) mejor caso, si el objetivo esta al inicio); espacio O(1).</para>
/// <para>
/// Convencion de "no encontrado": devuelve -1. Es la convencion estandar de las busquedas POR INDICE
/// (no existe la posicion -1) y no contradice AGENTS.md, que prohibe valores centinela para senalar el
/// estado de una ESTRUCTURA (p. ej. devolver null al desapilar una pila vacia): aqui no se lee ningun
/// elemento de una estructura vacia, solo se informa una posicion.
/// </para>
/// </remarks>
public static class BusquedaSecuencial
{
    /// <summary>Devuelve el indice de la primera aparicion de <paramref name="objetivo"/> en <c>datos[0..contar)</c>.</summary>
    /// <remarks>Tiempo O(n), con n = <paramref name="contar"/>; espacio O(1).</remarks>
    /// <typeparam name="T">Tipo de los elementos.</typeparam>
    /// <param name="datos">Arreglo donde buscar (puede estar desordenado).</param>
    /// <param name="contar">Cuantas posiciones validas tiene el arreglo, desde 0; las posteriores se ignoran.</param>
    /// <param name="objetivo">Valor buscado.</param>
    /// <param name="comparador">Igualdad a usar; si es <c>null</c>, <see cref="EqualityComparer{T}.Default"/>.</param>
    /// <returns>Indice de la primera coincidencia, o -1 si no se encuentra.</returns>
    /// <exception cref="ArgumentNullException">Si <paramref name="datos"/> es <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Si <paramref name="contar"/> es negativo o mayor que <c>datos.Length</c>.</exception>
    public static int Buscar<T>(T[] datos, int contar, T objetivo, IEqualityComparer<T>? comparador = null)
    {
        ArgumentNullException.ThrowIfNull(datos);
        ArgumentOutOfRangeException.ThrowIfNegative(contar);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(contar, datos.Length);

        IEqualityComparer<T> igualdad = comparador ?? EqualityComparer<T>.Default;
        for (int i = 0; i < contar; i++)
        {
            if (igualdad.Equals(datos[i], objetivo))
            {
                return i;
            }
        }

        return -1;
    }
}
