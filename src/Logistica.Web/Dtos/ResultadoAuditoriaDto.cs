namespace Logistica.Web.Dtos;

/// <summary>Respuesta de deshacer o rehacer: que operacion se movio de pila.</summary>
/// <param name="Accion">Accion.</param>
/// <param name="Descripcion">Descripcion.</param>
/// <param name="Estado">Estado.</param>
public sealed record ResultadoAuditoriaDto(string Accion, string Descripcion, AuditoriaDto Estado);
