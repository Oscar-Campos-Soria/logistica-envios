using System.Diagnostics.CodeAnalysis;

namespace Logistica.Estructuras.Contratos;

/// <summary>
/// Contrato de una cola FIFO (el primero en entrar es el primero en salir). Implementaciones:
/// <c>ColaCircular</c> (arreglo fijo) y <c>ColaEnlazada</c> (nodos, sin limite). Se usa en los buffers
/// de recepcion de pedidos. El recorrido va del frente al final.
/// </summary>
/// <typeparam name="T">Tipo de los elementos.</typeparam>
public interface ICola<T> : IEnumerable<T>
{
    /// <summary>Numero de elementos en la cola.</summary>
    int Contar { get; }

    /// <summary>Indica si la cola no contiene elementos.</summary>
    bool EstaVacia { get; }

    /// <summary>Agrega un elemento al final. Lanza <c>DesbordamientoException</c> si la cola tiene tope y esta llena.</summary>
    /// <param name="elemento">Elemento a encolar.</param>
    void Encolar(T elemento);

    /// <summary>Retira y devuelve el elemento del frente. Lanza <c>EstructuraVaciaException</c> si esta vacia.</summary>
    /// <returns>El elemento mas antiguo.</returns>
    T Desencolar();

    /// <summary>Intenta retirar el elemento del frente sin lanzar excepcion.</summary>
    /// <param name="elemento">Elemento retirado; indefinido si devuelve <c>false</c>.</param>
    /// <returns><c>true</c> si habia un elemento.</returns>
    bool IntentarDesencolar([MaybeNullWhen(false)] out T elemento);

    /// <summary>Devuelve el elemento del frente sin retirarlo. Lanza <c>EstructuraVaciaException</c> si esta vacia.</summary>
    /// <returns>El elemento mas antiguo.</returns>
    T VerFrente();

    /// <summary>Elimina todos los elementos sin retener referencias.</summary>
    void Limpiar();
}
