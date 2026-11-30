namespace Logistica.Estructuras.Contratos;

/// <summary>
/// Contrato de un grafo DIRIGIDO y PONDERADO con pesos no negativos. Se usa en el Ruteo (rutas optimas
/// entre nodos de distribucion). Una calle de doble sentido se modela con dos aristas (ver
/// <see cref="AgregarAristaBidireccional"/>). No admite aristas paralelas: agregar una arista que ya existe
/// reemplaza su peso.
/// </summary>
/// <remarks>
/// Las complejidades dependen de la implementacion. En la implementacion con lista de adyacencia
/// (<c>GrafoPonderado</c>): V = vertices, E = aristas, g = grado de salida del vertice; la busqueda
/// vertice -> indice es O(1) promedio (tabla hash).
/// Errores: vertice inexistente o arista inexistente -> <c>ClaveNoEncontradaException</c>;
/// vertice duplicado -> <c>ClaveDuplicadaException</c>; peso negativo, NaN o infinito -> <see cref="ArgumentOutOfRangeException"/>.
/// </remarks>
/// <typeparam name="T">Tipo del vertice (no nulo).</typeparam>
public interface IGrafo<T>
    where T : notnull
{
    /// <summary>Numero de vertices.</summary>
    int CantidadVertices { get; }

    /// <summary>Numero de aristas dirigidas (una calle de doble sentido cuenta 2).</summary>
    int CantidadAristas { get; }

    /// <summary>Agrega un vertice aislado. Lanza <c>ClaveDuplicadaException</c> si ya existe.</summary>
    /// <param name="vertice">Vertice a agregar.</param>
    void AgregarVertice(T vertice);

    /// <summary>Indica si el vertice existe.</summary>
    /// <param name="vertice">Vertice a buscar.</param>
    /// <returns><c>true</c> si existe.</returns>
    bool ContieneVertice(T vertice);

    /// <summary>
    /// Agrega la arista dirigida origen -> destino o, si ya existe, REEMPLAZA su peso.
    /// Los bucles (origen == destino) se permiten.
    /// </summary>
    /// <param name="origen">Vertice de origen (debe existir).</param>
    /// <param name="destino">Vertice de destino (debe existir).</param>
    /// <param name="peso">Peso finito mayor o igual a 0 (distancia, tiempo o costo).</param>
    void AgregarArista(T origen, T destino, double peso);

    /// <summary>Agrega (o reemplaza) las dos aristas a -> b y b -> a con el mismo peso.</summary>
    /// <param name="a">Un extremo (debe existir).</param>
    /// <param name="b">El otro extremo (debe existir).</param>
    /// <param name="peso">Peso finito mayor o igual a 0.</param>
    void AgregarAristaBidireccional(T a, T b, double peso);

    /// <summary>Elimina la arista origen -> destino si existe.</summary>
    /// <param name="origen">Vertice de origen (debe existir).</param>
    /// <param name="destino">Vertice de destino (debe existir).</param>
    /// <returns><c>true</c> si se elimino; <c>false</c> si no habia arista.</returns>
    bool EliminarArista(T origen, T destino);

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
