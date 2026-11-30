namespace Logistica.Web.Dtos;

/// <summary>Paso de la traza del monticulo: comparacion o intercambio de las posiciones I y J.</summary>
/// <param name="Operacion">Operacion.</param>
/// <param name="I">I.</param>
/// <param name="J">J.</param>
/// <param name="Tipo">Tipo.</param>
public sealed record PasoMonticuloDto(string Operacion, int I, int J, string Tipo);
