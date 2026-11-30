namespace Logistica.Web.Dtos;

/// <summary>Respuesta de POST /api/flota/asignar.</summary>
/// <param name="Asignaciones">Asignaciones en orden.</param>
/// <param name="Rechazados">Rechazados.</param>
/// <param name="Motivo">Motivo de detencion.</param>
/// <param name="FolioDetenido">Pedido que detuvo la asignacion (null si se vacio la cola).</param>
/// <param name="DescripcionMotivo">Explicacion.</param>
/// <param name="Estado">Flota actualizada.</param>
public sealed record ResultadoAsignarDto(AsignacionDto[] Asignaciones, RechazoDto[] Rechazados, string Motivo, long? FolioDetenido, string DescripcionMotivo, FlotaDto Estado);
