namespace Logistica.Estructuras.NoLineales;

/// <summary>
/// Traza de la <see cref="ColaPrioridad{TElemento, TPrioridad}"/>: comparaciones e intercambios de Flotar y Hundir con el
/// arreglo del monticulo antes y despues de cada operacion. Sin grabacion activa la cola no paga nada (una comparacion
/// con <c>null</c>: <c>registro?.Registrar(...)</c> no evalua sus argumentos).
/// </summary>
public static class TrazaColaPrioridad
{
    /// <summary>Empieza a grabar todas las operaciones de <paramref name="cola"/> hasta desechar la grabacion.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    /// <param name="cola">Cola a grabar.</param>
    /// <returns>La grabacion (usela con <c>using</c>).</returns>
    /// <exception cref="ArgumentNullException">Si la cola es <c>null</c>.</exception>
    /// <exception cref="ArgumentException">Si la cola ya tiene una grabacion activa.</exception>
    public static GrabacionMonticulo<TElemento, TPrioridad> Grabar<TElemento, TPrioridad>(ColaPrioridad<TElemento, TPrioridad> cola)
    {
        ArgumentNullException.ThrowIfNull(cola);
        return new GrabacionMonticulo<TElemento, TPrioridad>(cola);
    }

    /// <summary>Encola con traza.</summary>
    /// <remarks>Tiempo O(n) por las instantaneas (O(log n) de pasos), espacio O(n).</remarks>
    /// <param name="cola">Cola.</param>
    /// <param name="elemento">Elemento.</param>
    /// <param name="prioridad">Prioridad.</param>
    /// <returns>La traza de la operacion.</returns>
    public static TrazaOperacionMonticulo<TElemento, TPrioridad> Encolar<TElemento, TPrioridad>(
        ColaPrioridad<TElemento, TPrioridad> cola, TElemento elemento, TPrioridad prioridad)
    {
        using GrabacionMonticulo<TElemento, TPrioridad> grabacion = Grabar(cola);
        cola.Encolar(elemento, prioridad);
        return grabacion.Operaciones()[0];
    }

    /// <summary>Desencola con traza.</summary>
    /// <remarks>Tiempo O(n) por las instantaneas (O(log n) de pasos), espacio O(n).</remarks>
    /// <param name="cola">Cola.</param>
    /// <param name="elemento">Elemento extraido.</param>
    /// <returns>La traza de la operacion.</returns>
    /// <exception cref="Excepciones.EstructuraVaciaException">Si la cola esta vacia.</exception>
    public static TrazaOperacionMonticulo<TElemento, TPrioridad> Desencolar<TElemento, TPrioridad>(
        ColaPrioridad<TElemento, TPrioridad> cola, out TElemento elemento)
    {
        using GrabacionMonticulo<TElemento, TPrioridad> grabacion = Grabar(cola);
        elemento = cola.Desencolar();
        return grabacion.Operaciones()[0];
    }

    /// <summary>Arreglo del monticulo por posicion (la raiz en 0; hijos de i en 2i + 1 y 2i + 2).</summary>
    /// <remarks>Tiempo O(n), espacio O(n).</remarks>
    /// <param name="cola">Cola.</param>
    /// <returns>Arreglo nuevo.</returns>
    /// <exception cref="ArgumentNullException">Si la cola es <c>null</c>.</exception>
    public static EntradaMonticulo<TElemento, TPrioridad>[] Instantanea<TElemento, TPrioridad>(ColaPrioridad<TElemento, TPrioridad> cola)
    {
        ArgumentNullException.ThrowIfNull(cola);
        return cola.Instantanea();
    }
}
