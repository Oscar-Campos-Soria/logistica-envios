namespace Logistica.Web.Dtos;

/// <summary>Vehiculo con su carga.</summary>
/// <param name="Placa">Placa.</param>
/// <param name="CapacidadKg">Capacidad.</param>
/// <param name="CargaKg">Carga actual.</param>
/// <param name="Estado">EnBase o EnRuta.</param>
/// <param name="Base">Codigo del nodo base.</param>
/// <param name="Pedidos">Pedidos cargados.</param>
public sealed record VehiculoFlotaDto(string Placa, double CapacidadKg, double CargaKg, string Estado, string Base, PedidoDto[] Pedidos);
