namespace Logistica.Web.Dtos;

/// <summary>Estado completo de recepcion y despacho.</summary>
/// <param name="Buffer">Buffer.</param>
/// <param name="Monticulo">Monticulo.</param>
/// <param name="PendientesDeCarga">PendientesDeCarga.</param>
/// <param name="Pedidos">Pedidos.</param>
public sealed record DespachoDto(BufferDto Buffer, EntradaMonticuloDto[] Monticulo, PedidoDto[] PendientesDeCarga, PedidoDto[] Pedidos);
