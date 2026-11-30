namespace Logistica.Web.Dtos;

/// <summary>Parametros de la sesion de demostracion.</summary>
/// <param name="Semilla">Semilla.</param>
/// <param name="TipoBuffer">TipoBuffer.</param>
public sealed record SesionDto(int Semilla, string TipoBuffer);
