using Logistica.Dominio.Entidades;

namespace Logistica.Servicios.Ruteo;

/// <summary>Un tramo de la hoja de ruta con los nodos completos (nombres) y la distancia acumulada.</summary>
/// <param name="Desde">Nodo donde empieza el tramo.</param>
/// <param name="Hacia">Nodo donde termina el tramo.</param>
/// <param name="DistanciaKm">Distancia de este tramo.</param>
/// <param name="AcumuladoKm">Distancia total recorrida al llegar a <paramref name="Hacia"/>.</param>
public readonly record struct TramoEntrega(NodoDistribucion Desde, NodoDistribucion Hacia, double DistanciaKm, double AcumuladoKm);
