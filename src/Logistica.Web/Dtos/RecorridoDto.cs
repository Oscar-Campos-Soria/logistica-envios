namespace Logistica.Web.Dtos;

/// <summary>Recorrido de un vehiculo: el actual si esta en ruta o el planificado para su carga si esta en base.</summary>
/// <param name="Placa">Placa.</param>
/// <param name="Base">Codigo de la base.</param>
/// <param name="EnRuta">Si es el recorrido actual (en ruta) o solo planificado.</param>
/// <param name="Paradas">Codigos de las paradas en orden de visita.</param>
/// <param name="Tramos">Tramos con km y acumulado (incluye el regreso).</param>
/// <param name="Inalcanzables">Destinos sin camino.</param>
/// <param name="RegresaABase">Si el recorrido cierra en la base.</param>
/// <param name="DistanciaTotalKm">Distancia total.</param>
public sealed record RecorridoDto(string Placa, string Base, bool EnRuta, string[] Paradas, TramoDto[] Tramos, string[] Inalcanzables, bool RegresaABase, double DistanciaTotalKm);
