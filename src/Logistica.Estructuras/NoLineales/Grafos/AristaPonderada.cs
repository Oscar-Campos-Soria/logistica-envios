namespace Logistica.Estructuras.NoLineales.Grafos;

/// <summary>
/// Arista saliente guardada en la lista de adyacencia de un vertice: indice interno del destino y peso.
/// El origen no se guarda porque es implicito (la lista pertenece al vertice de origen).
/// </summary>
/// <remarks>Struct de solo lectura: 12 bytes de datos, copia O(1), sin basura en el monton.</remarks>
/// <param name="Destino">Indice interno (0..V-1) del vertice de destino.</param>
/// <param name="Peso">Peso de la arista (finito y mayor o igual a 0).</param>
public readonly record struct AristaPonderada(int Destino, double Peso);
