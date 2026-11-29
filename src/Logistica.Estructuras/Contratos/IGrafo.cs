namespace Logistica.Estructuras.Contratos;

/// <summary>
/// Contrato de un grafo dirigido y ponderado (pesos no negativos) representado con
/// listas de adyacencia propias. Se usara en el Ruteo (rutas optimas entre nodos de
/// distribucion). V = numero de vertices, E = numero de aristas, g = grado del vertice.
/// Las complejidades suponen un indice vertice -> posicion con busqueda O(1) promedio.
/// </summary>
/// <typeparam name="T">Tipo del vertice (no nulo).</typeparam>
public interface IGrafo<T>
    where T : notnull
{
    /// <summary>Numero de vertices. Tiempo O(1), espacio O(1).</summary>
    int CantidadVertices { get; }

    /// <summary>Numero de aristas. Tiempo O(1), espacio O(1).</summary>
    int CantidadAristas { get; }

    /// <summary>
    /// Agrega un vertice aislado.
    /// Tiempo O(1) amortizado, espacio O(1) adicional.
    /// Lanza <c>VerticeDuplicadoException</c> si el vertice ya existe.
    /// </summary>
    /// <param name="vertice">Vertice a agregar.</param>
    void AgregarVertice(T vertice);

    /// <summary>
    /// Agrega una arista dirigida origen -> destino con el peso indicado.
    /// Tiempo O(g) (verifica duplicados), espacio O(1) adicional.
    /// Lanza <c>VerticeNoEncontradoException</c> si algun extremo no existe y
    /// <c>PesoInvalidoException</c> si el peso es negativo.
    /// </summary>
    /// <param name="origen">Vertice de origen.</param>
    /// <param name="destino">Vertice de destino.</param>
    /// <param name="peso">Peso (distancia, tiempo o costo); debe ser mayor o igual a 0.</param>
    void AgregarArista(T origen, T destino, double peso);

    /// <summary>
    /// Elimina la arista origen -> destino.
    /// Tiempo O(g), espacio O(1).
    /// Lanza <c>AristaNoEncontradaException</c> si la arista no existe.
    /// </summary>
    /// <param name="origen">Vertice de origen.</param>
    /// <param name="destino">Vertice de destino.</param>
    void EliminarArista(T origen, T destino);

    /// <summary>Indica si el vertice existe. Tiempo O(1) promedio, espacio O(1).</summary>
    /// <param name="vertice">Vertice a buscar.</param>
    /// <returns><c>true</c> si existe.</returns>
    bool ContieneVertice(T vertice);

    /// <summary>Indica si existe la arista origen -> destino. Tiempo O(g), espacio O(1).</summary>
    /// <param name="origen">Vertice de origen.</param>
    /// <param name="destino">Vertice de destino.</param>
    /// <returns><c>true</c> si existe.</returns>
    bool ContieneArista(T origen, T destino);

    /// <summary>
    /// Devuelve el peso de la arista origen -> destino.
    /// Tiempo O(g), espacio O(1).
    /// Lanza <c>AristaNoEncontradaException</c> si la arista no existe.
    /// </summary>
    /// <param name="origen">Vertice de origen.</param>
    /// <param name="destino">Vertice de destino.</param>
    /// <returns>El peso de la arista.</returns>
    double ObtenerPeso(T origen, T destino);

    /// <summary>
    /// Devuelve los vecinos directos (destinos de las aristas salientes) en un arreglo nuevo.
    /// Tiempo O(g), espacio O(g).
    /// Lanza <c>VerticeNoEncontradoException</c> si el vertice no existe.
    /// </summary>
    /// <param name="vertice">Vertice de origen.</param>
    /// <returns>Arreglo con los vecinos.</returns>
    T[] ObtenerVecinos(T vertice);

    /// <summary>Devuelve todos los vertices en un arreglo nuevo. Tiempo O(V), espacio O(V).</summary>
    /// <returns>Arreglo con los vertices.</returns>
    T[] ObtenerVertices();
}
