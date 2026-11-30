namespace Logistica.Web.Dtos;

/// <summary>Buffer de recepcion: tipo, capacidad e indices del anillo si es circular, y contenido en orden FIFO.</summary>
/// <param name="Tipo">Tipo.</param>
/// <param name="Capacidad">Capacidad.</param>
/// <param name="IndiceFrente">IndiceFrente.</param>
/// <param name="IndiceFinal">IndiceFinal.</param>
/// <param name="Elementos">Elementos.</param>
public sealed record BufferDto(string Tipo, int? Capacidad, int? IndiceFrente, int? IndiceFinal, PedidoDto[] Elementos);
