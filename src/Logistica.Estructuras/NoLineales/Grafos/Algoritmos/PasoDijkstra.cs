namespace Logistica.Estructuras.NoLineales.Grafos.Algoritmos;

/// <summary>
/// Un paso de Dijkstra: extraccion de la cola del vertice no visitado de menor distancia y relajacion de sus
/// aristas salientes hacia vecinos aun no visitados.
/// </summary>
/// <typeparam name="T">Tipo del vertice.</typeparam>
public sealed class PasoDijkstra<T>
{
    internal PasoDijkstra(int numeroPaso, T verticeExtraido, double distanciaExtraida, RelajacionDijkstra<T>[] relajaciones)
    {
        NumeroPaso = numeroPaso;
        VerticeExtraido = verticeExtraido;
        DistanciaExtraida = distanciaExtraida;
        Relajaciones = relajaciones;
    }

    /// <summary>Numero de paso, desde 1.</summary>
    public int NumeroPaso { get; }

    /// <summary>Vertice extraido de la cola de prioridad (su distancia queda definitiva).</summary>
    public T VerticeExtraido { get; }

    /// <summary>Distancia definitiva del vertice extraido.</summary>
    public double DistanciaExtraida { get; }

    /// <summary>Relajaciones intentadas en este paso, en el orden de la lista de adyacencia.</summary>
    public RelajacionDijkstra<T>[] Relajaciones { get; }
}
