namespace Logistica.Estructuras.NoLineales.Grafos.Algoritmos;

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
