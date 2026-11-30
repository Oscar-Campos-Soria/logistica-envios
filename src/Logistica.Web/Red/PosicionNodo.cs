namespace Logistica.Web.Red;

/// <summary>Coordenada de presentacion de un nodo en la caja del mapa (no forma parte del dominio).</summary>
/// <param name="Codigo">Codigo del nodo.</param>
/// <param name="X">Coordenada horizontal (0 a la izquierda).</param>
/// <param name="Y">Coordenada vertical (0 arriba).</param>
public readonly record struct PosicionNodo(string Codigo, double X, double Y);
