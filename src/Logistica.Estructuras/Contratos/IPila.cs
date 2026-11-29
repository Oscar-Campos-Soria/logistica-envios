namespace Logistica.Estructuras.Contratos;

/// <summary>
/// Contrato de una pila (LIFO: el ultimo en entrar es el primero en salir).
/// Se usara en la Auditoria para la operacion de deshacer.
/// </summary>
/// <typeparam name="T">Tipo de los elementos almacenados.</typeparam>
public interface IPila<T> : IEnumerable<T>
{
    /// <summary>Numero de elementos en la pila. Tiempo O(1), espacio O(1).</summary>
    int Contar { get; }

    /// <summary>Indica si la pila no contiene elementos. Tiempo O(1), espacio O(1).</summary>
    bool EstaVacia { get; }

    /// <summary>
    /// Coloca un elemento en la cima de la pila.
    /// Tiempo O(1), espacio O(1) adicional por elemento.
    /// Lanza <c>DesbordamientoException</c> si la pila tiene capacidad maxima y ya esta llena.
    /// </summary>
    /// <param name="elemento">Elemento a apilar.</param>
    void Apilar(T elemento);

    /// <summary>
    /// Retira y devuelve el elemento de la cima.
    /// Tiempo O(1), espacio O(1).
    /// Lanza <c>EstructuraVaciaException</c> si la pila esta vacia.
    /// </summary>
    /// <returns>El elemento que estaba en la cima.</returns>
    T Desapilar();

    /// <summary>
    /// Devuelve el elemento de la cima sin retirarlo.
    /// Tiempo O(1), espacio O(1).
    /// Lanza <c>EstructuraVaciaException</c> si la pila esta vacia.
    /// </summary>
    /// <returns>El elemento de la cima.</returns>
    T VerCima();

    /// <summary>Elimina todos los elementos. Tiempo O(1), espacio O(1).</summary>
    void Limpiar();
}
