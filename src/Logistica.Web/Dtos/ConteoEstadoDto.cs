namespace Logistica.Web.Dtos;

/// <summary>Cuantos pedidos hay en un estado.</summary>
/// <param name="Estado">Estado.</param>
/// <param name="Cantidad">Cantidad.</param>
public sealed record ConteoEstadoDto(string Estado, int Cantidad);
