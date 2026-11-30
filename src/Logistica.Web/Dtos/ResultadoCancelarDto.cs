namespace Logistica.Web.Dtos;

/// <summary>Respuesta de cancelar un pedido.</summary>
/// <param name="Cancelado">Cancelado.</param>
/// <param name="Estado">Estado.</param>
public sealed record ResultadoCancelarDto(PedidoDto Cancelado, DespachoDto Estado);
