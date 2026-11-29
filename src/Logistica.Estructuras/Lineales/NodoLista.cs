namespace Logistica.Estructuras.Lineales;

/// <summary>
/// Nodo de la <see cref="ListaEnlazada{T}"/> doblemente enlazada.
/// Los enlaces solo los modifica la lista, para que nadie pueda romper su estructura desde fuera.
/// </summary>
/// <remarks>Espacio O(1) por nodo: el valor y dos referencias.</remarks>
/// <typeparam name="T">Tipo del valor almacenado.</typeparam>
public sealed class NodoLista<T>
{
    internal NodoLista(T valor)
    {
        Valor = valor;
    }

    /// <summary>Valor almacenado en el nodo.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public T Valor { get; set; }

    /// <summary>Nodo siguiente, o <c>null</c> si este es el ultimo (o si el nodo ya fue desenlazado).</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public NodoLista<T>? Siguiente { get; internal set; }

    /// <summary>Nodo anterior, o <c>null</c> si este es el primero (o si el nodo ya fue desenlazado).</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public NodoLista<T>? Anterior { get; internal set; }
}
