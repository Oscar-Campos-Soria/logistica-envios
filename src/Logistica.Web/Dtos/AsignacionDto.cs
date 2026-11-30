namespace Logistica.Web.Dtos;

/// <summary>Pedido asignado a un vehiculo.</summary>
/// <param name="Folio">Folio.</param>
/// <param name="Placa">Vehiculo.</param>
/// <param name="PesoKg">Peso.</param>
/// <param name="Origen">ColaDespacho o PendientesDeCarga.</param>
public sealed record AsignacionDto(long Folio, string Placa, double PesoKg, string Origen);
