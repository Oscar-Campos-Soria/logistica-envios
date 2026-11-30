namespace Logistica.Web.Dtos;

/// <summary>Pedido rechazado (cancelado) por no caber en ningun vehiculo de la flota.</summary>
/// <param name="Folio">Folio.</param>
/// <param name="PesoKg">Peso.</param>
/// <param name="Motivo">Motivo.</param>
public sealed record RechazoDto(long Folio, double PesoKg, string Motivo);
