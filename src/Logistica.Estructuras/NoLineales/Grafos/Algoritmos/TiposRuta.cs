namespace Logistica.Estructuras.NoLineales.Grafos.Algoritmos;

/// <summary>Un tramo de la hoja de ruta del transportista: de un nodo al siguiente del camino minimo.</summary>
/// <typeparam name="T">Tipo del vertice.</typeparam>
/// <param name="Desde">Nodo donde empieza el tramo.</param>
/// <param name="Hacia">Nodo donde termina el tramo.</param>
/// <param name="Peso">Costo de este tramo (peso de la arista Desde -> Hacia).</param>
/// <param name="Acumulado">Costo total desde el origen hasta <paramref name="Hacia"/>.</param>
public readonly record struct TramoRuta<T>(T Desde, T Hacia, double Peso, double Acumulado);

/// <summary>
/// Una relajacion intentada durante un paso de Dijkstra: se probo llegar a <paramref name="Vecino"/>
/// pasando por el vertice extraido.
/// </summary>
/// <typeparam name="T">Tipo del vertice.</typeparam>
/// <param name="Vecino">Vertice destino de la arista relajada.</param>
/// <param name="DistanciaAnterior">Distancia conocida al vecino antes de relajar (+Infinito si aun no se alcanzaba).</param>
/// <param name="DistanciaNueva">Distancia CANDIDATA por el vertice extraido: dist(extraido) + peso de la arista.</param>
/// <param name="Mejoro"><c>true</c> si la candidata era menor y reemplazo a la anterior.</param>
public readonly record struct RelajacionDijkstra<T>(T Vecino, double DistanciaAnterior, double DistanciaNueva, bool Mejoro);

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
