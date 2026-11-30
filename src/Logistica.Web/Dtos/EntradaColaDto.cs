namespace Logistica.Web.Dtos;

/// <summary>Entrada de la cola de prioridad de Dijkstra.</summary>
/// <param name="Vertice">Vertice.</param>
/// <param name="Distancia">Prioridad con la que se encolo.</param>
/// <param name="Obsoleta">Si se descartara al desencolarla (eliminacion perezosa).</param>
public sealed record EntradaColaDto(string Vertice, double Distancia, bool Obsoleta);
