namespace Logistica.Web.Dtos;

/// <summary>Indicadores del tablero.</summary>
/// <param name="PedidosPorEstado">PedidosPorEstado.</param>
/// <param name="EnBuffer">EnBuffer.</param>
/// <param name="EnCola">EnCola.</param>
/// <param name="PendientesDeCarga">PendientesDeCarga.</param>
/// <param name="Entregados">Entregados.</param>
/// <param name="EntregasFallidas">Entregas fallidas registradas.</param>
/// <param name="VehiculosEnRuta">Vehiculos en ruta.</param>
/// <param name="Flota">Flota.</param>
/// <param name="OperacionesDeshacer">OperacionesDeshacer.</param>
/// <param name="OperacionesRehacer">OperacionesRehacer.</param>
/// <param name="Sesion">Sesion.</param>
public sealed record DashboardDto(ConteoEstadoDto[] PedidosPorEstado, int EnBuffer, int EnCola, int PendientesDeCarga, int Entregados, int EntregasFallidas, int VehiculosEnRuta, VehiculoDto[] Flota, int OperacionesDeshacer, int OperacionesRehacer, SesionDto Sesion);
