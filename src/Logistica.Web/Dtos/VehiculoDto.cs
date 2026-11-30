namespace Logistica.Web.Dtos;

/// <summary>Ocupacion de un vehiculo.</summary>
/// <param name="Placa">Placa.</param>
/// <param name="CapacidadKg">CapacidadKg.</param>
/// <param name="CargaKg">CargaKg.</param>
/// <param name="Pedidos">Pedidos.</param>
/// <param name="Estado">Estado.</param>
public sealed record VehiculoDto(string Placa, double CapacidadKg, double CargaKg, int Pedidos, string Estado);
