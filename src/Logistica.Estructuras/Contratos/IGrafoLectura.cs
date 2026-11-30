namespace Logistica.Estructuras.Contratos;

/// <summary>
/// Vista de SOLO LECTURA de un grafo dirigido y ponderado: permite consultar vertices, aristas y pesos, pero no
/// modificarlos. La usa, por ejemplo, la red logistica para exponer su grafo sin que nadie lo altere desde fuera.
/// </summary>
/// <remarks>Ver <see cref="IGrafo{T}"/> para la semantica completa, las complejidades y los errores.</remarks>
/// <typeparam name="T">Tipo del vertice (no nulo).</typeparam>
public interface IGrafoLectura<T>
    where T : notnull
{
    /// <summary>Numero de vertices.</summary>
    int CantidadVertices { get; }

    /// <summary>Numero de aristas dirigidas (una calle de doble sentido cuenta 2).</summary>
    int CantidadAristas { get; }

    /// <summary>Indica si el vertice existe.</summary>
    /// <param name="vertice">Vertice a buscar.</param>
    /// <returns><c>true</c> si existe.</returns>
    bool ContieneVertice(T vertice);

    /// <summary>Indica si existe la arista origen -> destino.</summary>
    /// <param name="origen">Vertice de origen (debe existir).</param>
    /// <param name="destino">Vertice de destino (debe existir).</param>
    /// <returns><c>true</c> si existe.</returns>
    bool ExisteArista(T origen, T destino);

    /// <summary>Devuelve el peso de la arista origen -> destino. Lanza <c>ClaveNoEncontradaException</c> si no existe.</summary>
    /// <param name="origen">Vertice de origen.</param>
    /// <param name="destino">Vertice de destino.</param>
    /// <returns>El peso de la arista.</returns>
    double ObtenerPeso(T origen, T destino);

    /// <summary>Devuelve los destinos de las aristas que salen del vertice, en un arreglo nuevo.</summary>
    /// <param name="vertice">Vertice de origen (debe existir).</param>
    /// <returns>Arreglo con los vecinos.</returns>
    T[] Vecinos(T vertice);

    /// <summary>Devuelve todos los vertices en orden de insercion, en un arreglo nuevo.</summary>
    /// <returns>Arreglo con los vertices.</returns>
    T[] Vertices();
}
