namespace Logistica.Estructuras.NoLineales.Grafos.Algoritmos;

/// <summary>
/// Una entrada de la cola de prioridad de Dijkstra en un estado de la traza: el vertice, la distancia con la que se
/// encolo y si ya es OBSOLETA (el vertice ya es definitivo o su distancia se mejoro despues de encolarla). Las
/// obsoletas siguen dentro de la cola hasta que se desencolan y se descartan (eliminacion perezosa).
/// </summary>
/// <remarks>Tiempo O(1), espacio O(1).</remarks>
/// <typeparam name="T">Tipo del vertice.</typeparam>
/// <param name="Vertice">Vertice encolado.</param>
/// <param name="Distancia">Distancia tentativa con la que se encolo (su prioridad).</param>
/// <param name="Obsoleta"><c>true</c> si al desencolarla se descartara.</param>
public readonly record struct EntradaColaDijkstra<T>(T Vertice, double Distancia, bool Obsoleta);
