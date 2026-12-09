namespace Logistica.Web.Dtos;

/// <summary>Cuerpo de POST /api/flota/vehiculos.</summary>
/// <param name="Placa">Placa (por ejemplo VAN-150).</param>
/// <param name="CapacidadKg">Capacidad en kg.</param>
/// <param name="Base">Codigo de un almacen central.</param>
public sealed record SolicitudVehiculo(string? Placa, double CapacidadKg, string? Base);
