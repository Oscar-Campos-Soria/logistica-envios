namespace Logistica.Web.Dtos;

/// <summary>Cuerpo de POST /api/clientes y PUT /api/clientes/{id}.</summary>
/// <param name="Nombre">Nombre.</param>
/// <param name="Domicilio">Codigo de un nodo Domicilio de la red.</param>
public sealed record SolicitudCliente(string? Nombre, string? Domicilio);
