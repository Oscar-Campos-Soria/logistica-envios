namespace Logistica.Web.Dtos;

/// <summary>Cuerpo opcional de POST /api/sesion/reiniciar: semilla y tipo de buffer (estatico o dinamico).</summary>
/// <param name="Semilla">Semilla.</param>
/// <param name="Buffer">Buffer.</param>
public sealed record SolicitudReinicio(int? Semilla, string? Buffer);
