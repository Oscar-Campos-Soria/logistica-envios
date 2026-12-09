namespace Logistica.Web.Dtos;

/// <summary>Respuesta de POST /api/pedidos.</summary>
/// <param name="Pedido">Pedido registrado.</param>
/// <param name="Guias">Guias generadas, en el orden de los paquetes.</param>
public sealed record ResultadoPedidoDto(PedidoDto Pedido, string[] Guias);
