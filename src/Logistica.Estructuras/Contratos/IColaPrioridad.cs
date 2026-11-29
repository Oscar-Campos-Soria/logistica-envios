using System.Diagnostics.CodeAnalysis;

namespace Logistica.Estructuras.Contratos;

/// <summary>
/// Contrato de una cola de prioridad. La implementacion prevista es un monticulo binario
/// minimo sobre un arreglo propio; el orden de las prioridades lo define un comparador.
/// Se usara en el Despacho priorizado de pedidos. La prioridad "menor" segun el comparador
/// sale primero; a igual prioridad sale primero el que entro primero (FIFO estable).
/// </summary>
/// <typeparam name="TElemento">Tipo de los elementos almacenados.</typeparam>
/// <typeparam name="TPrioridad">Tipo de la prioridad asociada a cada elemento.</typeparam>
public interface IColaPrioridad<TElemento, TPrioridad>
{
    /// <summary>Numero de elementos en la cola. Tiempo O(1), espacio O(1).</summary>
    int Contar { get; }

    /// <summary>Indica si la cola no contiene elementos. Tiempo O(1), espacio O(1).</summary>
    bool EstaVacia { get; }

    /// <summary>
    /// Inserta un elemento con su prioridad respetando la propiedad de monticulo (flotar).
    /// Tiempo O(log n) amortizado (O(n) solo cuando se redimensiona el arreglo), espacio O(1) amortizado.
    /// </summary>
    /// <param name="elemento">Elemento a insertar.</param>
    /// <param name="prioridad">Prioridad del elemento.</param>
    void Encolar(TElemento elemento, TPrioridad prioridad);

    /// <summary>
    /// Retira y devuelve el elemento de mayor prioridad (hundir).
    /// Tiempo O(log n), espacio O(1).
    /// Lanza <c>EstructuraVaciaException</c> si la cola esta vacia.
    /// </summary>
    /// <returns>El elemento de mayor prioridad.</returns>
    TElemento Desencolar();

    /// <summary>
    /// Intenta retirar el elemento de mayor prioridad sin lanzar excepcion.
    /// Tiempo O(log n), espacio O(1).
    /// </summary>
    /// <param name="elemento">Elemento retirado; indefinido si devuelve <c>false</c>.</param>
    /// <param name="prioridad">Prioridad del elemento retirado; indefinida si devuelve <c>false</c>.</param>
    /// <returns><c>true</c> si habia un elemento que retirar.</returns>
    bool IntentarDesencolar([MaybeNullWhen(false)] out TElemento elemento, [MaybeNullWhen(false)] out TPrioridad prioridad);

    /// <summary>
    /// Devuelve el elemento de mayor prioridad sin retirarlo.
    /// Tiempo O(1), espacio O(1).
    /// Lanza <c>EstructuraVaciaException</c> si la cola esta vacia.
    /// </summary>
    /// <returns>El elemento de mayor prioridad.</returns>
    TElemento VerFrente();

    /// <summary>Elimina todos los elementos. Tiempo O(n), espacio O(1).</summary>
    void Limpiar();
}
