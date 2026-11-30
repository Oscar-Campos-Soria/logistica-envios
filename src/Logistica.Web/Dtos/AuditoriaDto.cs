namespace Logistica.Web.Dtos;

/// <summary>Pilas de deshacer y rehacer (de la cima al fondo) y las ultimas entradas de la bitacora.</summary>
/// <param name="Deshacer">Deshacer.</param>
/// <param name="Rehacer">Rehacer.</param>
/// <param name="Bitacora">Bitacora.</param>
/// <param name="TotalBitacora">TotalBitacora.</param>
public sealed record AuditoriaDto(string[] Deshacer, string[] Rehacer, RegistroBitacoraDto[] Bitacora, int TotalBitacora);
