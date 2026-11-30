namespace Logistica.Web.Dtos;

/// <summary>Respuesta de POST /api/rutas/calcular: ruta minima y traza completa de Dijkstra desde el origen.</summary>
/// <param name="Origen">Codigo de origen.</param>
/// <param name="Destino">Codigo de destino.</param>
/// <param name="DistanciaKm">Distancia minima.</param>
/// <param name="Camino">Codigos del camino, de origen a destino.</param>
/// <param name="HojaDeRuta">Tramos con acumulado.</param>
/// <param name="Vertices">Orden de los vertices en los arreglos de cada estado.</param>
/// <param name="Pasos">Pasos de Dijkstra.</param>
/// <param name="Estados">Pasos + 1 estados (el 0 es el inicial).</param>
/// <param name="EntradasDescartadas">Total de entradas obsoletas descartadas.</param>
public sealed record ResultadoRutaDto(
    string Origen, string Destino, double DistanciaKm, string[] Camino, TramoDto[] HojaDeRuta, string[] Vertices, PasoDijkstraDto[] Pasos, EstadoDijkstraDto[] Estados, int EntradasDescartadas);
