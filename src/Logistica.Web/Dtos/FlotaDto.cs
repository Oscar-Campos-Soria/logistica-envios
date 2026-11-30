namespace Logistica.Web.Dtos;

/// <summary>Estado de la flota y del reparto.</summary>
/// <param name="Vehiculos">Vehiculos.</param>
/// <param name="Entregados">Entregas confirmadas.</param>
/// <param name="EntregasFallidas">Entregas fallidas registradas.</param>
/// <param name="PendientesDeCarga">Despachados que esperan vehiculo.</param>
/// <param name="EnCola">Pedidos en la cola de despacho.</param>
public sealed record FlotaDto(VehiculoFlotaDto[] Vehiculos, int Entregados, int EntregasFallidas, int PendientesDeCarga, int EnCola);
