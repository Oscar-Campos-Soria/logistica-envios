namespace Logistica.Web.Dtos;

/// <summary>Estado de Dijkstra tras un paso (0 = inicial); arreglos alineados con <c>Vertices</c> de la ruta.</summary>
/// <param name="Paso">Numero de paso.</param>
/// <param name="Distancias">Distancia tentativa (null = infinito).</param>
/// <param name="Predecesores">Codigo del predecesor (null = sin predecesor).</param>
/// <param name="Visitados">Distancia definitiva.</param>
/// <param name="Cola">Cola de prioridad ordenada por distancia.</param>
/// <param name="Descartadas">Entradas obsoletas descartadas hasta este estado.</param>
public sealed record EstadoDijkstraDto(int Paso, double?[] Distancias, string?[] Predecesores, bool[] Visitados, EntradaColaDto[] Cola, int Descartadas);
