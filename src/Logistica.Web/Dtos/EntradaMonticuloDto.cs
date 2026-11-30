namespace Logistica.Web.Dtos;

/// <summary>Una posicion del arreglo del monticulo de despacho.</summary>
/// <param name="Indice">Indice.</param>
/// <param name="Folio">Folio.</param>
/// <param name="Prioridad">Prioridad.</param>
/// <param name="Estado">Estado.</param>
/// <param name="FechaRegistro">FechaRegistro.</param>
public sealed record EntradaMonticuloDto(int Indice, long Folio, string Prioridad, string Estado, DateTime FechaRegistro);
