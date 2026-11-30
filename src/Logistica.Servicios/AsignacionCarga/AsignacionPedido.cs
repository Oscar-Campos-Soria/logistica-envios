namespace Logistica.Servicios.AsignacionCarga;

/// <summary>Un pedido asignado a un vehiculo.</summary>
/// <param name="Folio">Folio del pedido.</param>
/// <param name="Placa">Placa del vehiculo.</param>
/// <param name="PesoKg">Peso del pedido.</param>
/// <param name="Origen">Si venia de la cola de prioridad o de los despachados pendientes de carga.</param>
public readonly record struct AsignacionPedido(long Folio, string Placa, double PesoKg, OrigenAsignacion Origen);
