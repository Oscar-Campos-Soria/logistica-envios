namespace Logistica.Web.Dtos;

/// <summary>Paquete con su guia.</summary>
/// <param name="Guia">Numero de guia.</param>
/// <param name="PesoKg">Peso.</param>
/// <param name="Prioridad">Prioridad.</param>
/// <param name="CodigoPostal">Codigo postal de destino.</param>
public sealed record PaqueteDto(string Guia, double PesoKg, string Prioridad, string CodigoPostal);
