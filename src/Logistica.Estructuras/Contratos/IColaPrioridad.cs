namespace Logistica.Estructuras.Contratos;

/// <summary>
/// Contrato de una cola de prioridad. La implementacion prevista es un heap binario
/// sobre un arreglo propio; el orden lo define un comparador recibido en el constructor.
/// Se usara en el Despacho priorizado de pedidos.
/// </summary>
/// <typeparam name="T">Tipo de los elementos almacenados.</typeparam>
public interface IColaPrioridad<T>
{
    /// <summary>Numero de elementos en la cola. Tiempo O(1), espacio O(1).</summary>
    int Cantidad { get; }

    /// <summary>Indica si la cola no contiene elementos. Tiempo O(1), espacio O(1).</summary>
    bool EstaVacia { get; }

    /// <summary>
    /// Inserta un elemento respetando la propiedad de heap (flotar / sift-up).
    /// Tiempo O(log n) (O(n) amortizado solo al redimensionar el arreglo), espacio O(1) adicional.
    /// </summary>
    /// <param name="elemento">Elemento a insertar.</param>
    void Encolar(T elemento);

    /// <summary>
    /// Retira y devuelve el elemento de mayor prioridad (hundir / sift-down).
    /// Tiempo O(log n), espacio O(1).
    /// Lanza <c>EstructuraVaciaException</c> si la cola esta vacia.
    /// </summary>
    /// <returns>El elemento de mayor prioridad.</returns>
    T Desencolar();

    /// <summary>
    /// Devuelve el elemento de mayor prioridad sin retirarlo.
    /// Tiempo O(1), espacio O(1).
    /// Lanza <c>EstructuraVaciaException</c> si la cola esta vacia.
    /// </summary>
    /// <returns>El elemento de mayor prioridad.</returns>
    T VerTope();

    /// <summary>Elimina todos los elementos. Tiempo O(1), espacio O(1).</summary>
    void Limpiar();
}
