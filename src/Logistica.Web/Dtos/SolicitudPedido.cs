namespace Logistica.Web.Dtos;

/// <summary>Cuerpo de POST /api/pedidos.</summary>
/// <param name="ClienteId">Id del cliente.</param>
/// <param name="Paquetes">Paquetes (al menos uno).</param>
public sealed record SolicitudPedido(int ClienteId, SolicitudPaquete[]? Paquetes);
