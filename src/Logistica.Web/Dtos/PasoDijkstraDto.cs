namespace Logistica.Web.Dtos;

/// <summary>Paso de Dijkstra: extraccion y relajaciones.</summary>
/// <param name="Numero">Numero de paso (desde 1).</param>
/// <param name="Extraido">Vertice extraido.</param>
/// <param name="Distancia">Su distancia definitiva.</param>
/// <param name="Relajaciones">Relajaciones en orden.</param>
public sealed record PasoDijkstraDto(int Numero, string Extraido, double Distancia, RelajacionDto[] Relajaciones);
