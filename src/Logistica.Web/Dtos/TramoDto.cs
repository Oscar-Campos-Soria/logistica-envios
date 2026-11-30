namespace Logistica.Web.Dtos;

/// <summary>Tramo de una hoja de ruta o de un recorrido.</summary>
/// <param name="Desde">Codigo donde empieza.</param>
/// <param name="Hacia">Codigo donde termina.</param>
/// <param name="Km">Distancia del tramo.</param>
/// <param name="AcumuladoKm">Distancia acumulada al llegar.</param>
public sealed record TramoDto(string Desde, string Hacia, double Km, double AcumuladoKm);
