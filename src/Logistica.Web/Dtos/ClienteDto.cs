namespace Logistica.Web.Dtos;

/// <summary>Cliente del directorio.</summary>
/// <param name="Id">Id.</param>
/// <param name="Nombre">Nombre.</param>
/// <param name="Domicilio">Codigo del nodo de su domicilio.</param>
/// <param name="NombreDomicilio">Nombre del nodo.</param>
/// <param name="CodigoPostal">Codigo postal (el del nodo).</param>
/// <param name="Accesible">Si el domicilio se alcanza por la red (DOM-12 no).</param>
/// <param name="PedidosActivos">Pedidos ni Entregados ni Cancelados.</param>
public sealed record ClienteDto(int Id, string Nombre, string Domicilio, string NombreDomicilio, string CodigoPostal, bool Accesible, int PedidosActivos);
