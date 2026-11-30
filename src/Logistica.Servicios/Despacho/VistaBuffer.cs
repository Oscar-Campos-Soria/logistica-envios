namespace Logistica.Servicios.Despacho;

/// <summary>Foto del buffer de recepcion para mostrarlo.</summary>
/// <param name="Elementos">Contenido en orden FIFO (el primero es el siguiente en salir).</param>
/// <param name="Capacidad">Capacidad fija si es circular; <c>null</c> si es dinamico.</param>
/// <param name="IndiceFrente">Casilla del frente si es circular; <c>null</c> si es dinamico.</param>
/// <typeparam name="T">Tipo del elemento.</typeparam>
public sealed record VistaBuffer<T>(T[] Elementos, int? Capacidad, int? IndiceFrente);
