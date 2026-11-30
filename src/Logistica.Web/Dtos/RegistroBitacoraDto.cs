namespace Logistica.Web.Dtos;

/// <summary>Entrada de la bitacora de auditoria.</summary>
/// <param name="Numero">Numero.</param>
/// <param name="Fecha">Fecha.</param>
/// <param name="Tipo">Tipo.</param>
/// <param name="Descripcion">Descripcion.</param>
public sealed record RegistroBitacoraDto(int Numero, DateTime Fecha, string Tipo, string Descripcion);
