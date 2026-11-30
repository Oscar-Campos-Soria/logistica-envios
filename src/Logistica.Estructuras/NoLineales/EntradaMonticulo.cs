namespace Logistica.Estructuras.NoLineales;

/// <summary>Contenido de una posicion del arreglo del monticulo (instantanea para la traza).</summary>
/// <param name="Elemento">Elemento.</param>
/// <param name="Prioridad">Prioridad.</param>
/// <typeparam name="TElemento">Tipo del elemento.</typeparam>
/// <typeparam name="TPrioridad">Tipo de la prioridad.</typeparam>
public readonly record struct EntradaMonticulo<TElemento, TPrioridad>(TElemento Elemento, TPrioridad Prioridad);
