namespace Logistica.Web.Dtos;

/// <summary>Traza de un Encolar o Desencolar: pasos y el arreglo antes del primer paso y despues de cada uno (Estados.Length = Pasos.Length + 1). Folio = pedido encolado o extraido.</summary>
/// <param name="Operacion">Operacion.</param>
/// <param name="Folio">Folio.</param>
/// <param name="Pasos">Pasos.</param>
/// <param name="Estados">Estados.</param>
public sealed record TrazaMonticuloDto(string Operacion, long Folio, PasoMonticuloDto[] Pasos, EntradaMonticuloDto[][] Estados);
