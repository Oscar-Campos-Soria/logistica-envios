namespace Logistica.Web.Dtos;

/// <summary>Pedido tal como lo muestra la interfaz.</summary>
/// <param name="Folio">Folio.</param>
/// <param name="Prioridad">Prioridad.</param>
/// <param name="Estado">Estado.</param>
/// <param name="PesoKg">PesoKg.</param>
/// <param name="Paquetes">Paquetes.</param>
/// <param name="Cliente">Cliente.</param>
/// <param name="Domicilio">Domicilio.</param>
/// <param name="FechaRegistro">FechaRegistro.</param>
public sealed record PedidoDto(long Folio, string Prioridad, string Estado, double PesoKg, int Paquetes, string Cliente, string Domicilio, DateTime FechaRegistro);
