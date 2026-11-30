namespace Logistica.Estructuras.Contratos;

/// <summary>
/// Contrato de un grafo DIRIGIDO y PONDERADO con pesos no negativos: las consultas de <see cref="IGrafoLectura{T}"/>
/// mas las operaciones que lo modifican. Se usa en el Ruteo (rutas optimas entre nodos de distribucion). Una calle
/// de doble sentido se modela con dos aristas (ver <see cref="AgregarAristaBidireccional"/>). No admite aristas
/// paralelas: agregar una arista que ya existe reemplaza su peso.
/// </summary>
/// <remarks>
/// Las complejidades dependen de la implementacion. En la implementacion con lista de adyacencia
/// (<c>GrafoPonderado</c>): V = vertices, E = aristas, g = grado de salida del vertice; la busqueda
/// vertice -> indice es O(1) promedio (tabla hash).
/// Errores: vertice inexistente o arista inexistente -> <c>ClaveNoEncontradaException</c>;
/// vertice duplicado -> <c>ClaveDuplicadaException</c>; peso negativo, NaN o infinito -> <see cref="ArgumentOutOfRangeException"/>.
/// </remarks>
/// <typeparam name="T">Tipo del vertice (no nulo).</typeparam>
public interface IGrafo<T> : IGrafoLectura<T>
    where T : notnull
{
    /// <summary>Agrega un vertice aislado. Lanza <c>ClaveDuplicadaException</c> si ya existe.</summary>
    /// <param name="vertice">Vertice a agregar.</param>
    void AgregarVertice(T vertice);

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
}
