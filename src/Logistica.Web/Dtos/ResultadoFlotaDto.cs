namespace Logistica.Web.Dtos;

/// <summary>Respuesta de iniciar o finalizar ruta, entregar y entrega fallida.</summary>
/// <param name="Mensaje">Descripcion de la operacion (la misma que queda en la auditoria).</param>
/// <param name="Estado">Flota actualizada.</param>
public sealed record ResultadoFlotaDto(string Mensaje, FlotaDto Estado);
