namespace Logistica.Servicios.AsignacionCarga;

/// <summary>Un pedido rechazado (cancelado) porque nunca cabra en la flota.</summary>
/// <param name="Folio">Folio del pedido.</param>
/// <param name="PesoKg">Peso del pedido.</param>
/// <param name="Motivo">Explicacion.</param>
public readonly record struct PedidoRechazado(long Folio, double PesoKg, string Motivo);
