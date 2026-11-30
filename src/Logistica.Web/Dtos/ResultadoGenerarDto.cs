namespace Logistica.Web.Dtos;

/// <summary>Respuesta de generar pedidos.</summary>
/// <param name="Generados">Generados.</param>
/// <param name="Estado">Estado.</param>
public sealed record ResultadoGenerarDto(int Generados, DespachoDto Estado);
