namespace Logistica.Web.Dtos;

/// <summary>Paquete del alta manual.</summary>
/// <param name="PesoKg">Peso en kg (0.1 a 1000).</param>
/// <param name="Prioridad">Express o Estandar.</param>
public sealed record SolicitudPaquete(double PesoKg, string? Prioridad);
