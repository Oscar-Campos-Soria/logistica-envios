namespace Logistica.Web.Dtos;

/// <summary>Respuesta de procesar la recepcion: una traza por cada Encolar.</summary>
/// <param name="Procesados">Procesados.</param>
/// <param name="Trazas">Trazas.</param>
/// <param name="Estado">Estado.</param>
public sealed record ResultadoProcesarDto(int Procesados, TrazaMonticuloDto[] Trazas, DespachoDto Estado);
