namespace Logistica.Web.Dtos;

/// <summary>Relajacion de una arista en un paso de Dijkstra.</summary>
/// <param name="Vecino">Vertice destino de la arista.</param>
/// <param name="Anterior">Distancia anterior (null = infinito).</param>
/// <param name="Nueva">Distancia candidata por el vertice extraido.</param>
/// <param name="Mejoro">Si la candidata reemplazo a la anterior.</param>
public sealed record RelajacionDto(string Vecino, double? Anterior, double Nueva, bool Mejoro);
