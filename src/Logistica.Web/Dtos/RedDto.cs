namespace Logistica.Web.Dtos;

/// <summary>Red completa para el mapa.</summary>
/// <param name="Nodos">Nodos con coordenadas.</param>
/// <param name="Aristas">Calles.</param>
/// <param name="Matriz">Matriz de adyacencia de los nodos que no son domicilio.</param>
/// <param name="Ancho">Ancho de la caja de coordenadas.</param>
/// <param name="Alto">Alto de la caja de coordenadas.</param>
/// <param name="Inaccesible">Codigo del domicilio sin acceso.</param>
public sealed record RedDto(NodoRedDto[] Nodos, AristaRedDto[] Aristas, MatrizAdyacenciaDto Matriz, double Ancho, double Alto, string Inaccesible);
