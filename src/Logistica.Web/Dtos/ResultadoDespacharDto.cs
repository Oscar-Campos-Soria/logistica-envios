namespace Logistica.Web.Dtos;

/// <summary>Respuesta de despachar: el pedido y la traza de cada Desencolar (incluidos los descartes perezosos).</summary>
/// <param name="Despachado">Despachado.</param>
/// <param name="Trazas">Trazas.</param>
/// <param name="Estado">Estado.</param>
public sealed record ResultadoDespacharDto(PedidoDto Despachado, TrazaMonticuloDto[] Trazas, DespachoDto Estado);
