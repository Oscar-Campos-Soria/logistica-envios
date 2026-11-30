namespace Logistica.Web.Dtos;

/// <summary>Nodo del mapa con su coordenada de presentacion.</summary>
/// <param name="Codigo">Codigo.</param>
/// <param name="Nombre">Nombre.</param>
/// <param name="Tipo">AlmacenCentral, CentroAcopio o Domicilio.</param>
/// <param name="CodigoPostal">Codigo postal.</param>
/// <param name="X">Coordenada horizontal.</param>
/// <param name="Y">Coordenada vertical.</param>
public sealed record NodoRedDto(string Codigo, string Nombre, string Tipo, string CodigoPostal, double X, double Y);
