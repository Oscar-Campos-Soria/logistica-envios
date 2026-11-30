namespace Logistica.Web.Dtos;

/// <summary>Cuerpo de POST /api/reparto/fallida/{folio}.</summary>
/// <param name="Motivo">Motivo de la entrega fallida (obligatorio).</param>
public sealed record SolicitudEntregaFallida(string? Motivo);
