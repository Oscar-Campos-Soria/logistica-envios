namespace Logistica.Estructuras.NoLineales.Grafos.Algoritmos;

/// <summary>Un tramo de la hoja de ruta del transportista: de un nodo al siguiente del camino minimo.</summary>
/// <typeparam name="T">Tipo del vertice.</typeparam>
/// <param name="Desde">Nodo donde empieza el tramo.</param>
/// <param name="Hacia">Nodo donde termina el tramo.</param>
/// <param name="Peso">Costo de este tramo (peso de la arista Desde -> Hacia).</param>
/// <param name="Acumulado">Costo total desde el origen hasta <paramref name="Hacia"/>.</param>
public readonly record struct TramoRuta<T>(T Desde, T Hacia, double Peso, double Acumulado);
