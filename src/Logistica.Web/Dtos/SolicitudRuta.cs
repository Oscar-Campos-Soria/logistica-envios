namespace Logistica.Web.Dtos;

/// <summary>Cuerpo de POST /api/rutas/calcular.</summary>
/// <param name="Origen">Codigo del nodo de origen.</param>
/// <param name="Destino">Codigo del nodo de destino.</param>
public sealed record SolicitudRuta(string Origen, string Destino);
