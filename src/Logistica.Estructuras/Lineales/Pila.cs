using System.Collections;
using Logistica.Estructuras.Contratos;
using Logistica.Estructuras.Excepciones;

namespace Logistica.Estructuras.Lineales;

/// <summary>
/// Pila generica (LIFO) implementada con nodos enlazados simples propios; la cima es el
/// primer nodo de la cadena. Opcionalmente acepta una capacidad maxima.
/// </summary>
/// <remarks>
/// <para>Espacio total: O(n); cada nodo guarda el valor y una referencia al nodo de abajo.</para>
/// <para>
/// Al desapilar, el nodo retirado se desenlaza (su referencia <c>Abajo</c> se anula y su valor se
/// pone en <c>default</c>), de modo que la pila no retiene el objeto retirado.
/// </para>
/// <para>El recorrido con <c>foreach</c> va de la cima al fondo y lanza <see cref="InvalidOperationException"/> si la pila se modifica durante el recorrido.</para>
/// </remarks>
/// <typeparam name="T">Tipo de los elementos.</typeparam>
public sealed class Pila<T> : IPila<T>
{
    private readonly int? _capacidadMaxima;
    private Nodo? _cima;
    private int _contar;
    private int _version;

    /// <summary>Crea una pila vacia sin limite de capacidad.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public Pila()
    {
    }

    /// <summary>Crea una pila vacia que admite como maximo <paramref name="capacidadMaxima"/> elementos.</summary>
    /// <remarks>Tiempo O(1), espacio O(1) (los nodos se crean al apilar, no se reservan por adelantado).</remarks>
    /// <param name="capacidadMaxima">Numero maximo de elementos; debe ser mayor que 0.</param>
    /// <exception cref="ArgumentOutOfRangeException">Si <paramref name="capacidadMaxima"/> es menor o igual a 0.</exception>
    public Pila(int capacidadMaxima)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacidadMaxima);
        _capacidadMaxima = capacidadMaxima;
    }

    /// <summary>Numero de elementos en la pila.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public int Contar => _contar;

    /// <summary>Indica si la pila no contiene elementos.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public bool EstaVacia => _contar == 0;

    /// <summary>Capacidad maxima configurada, o <c>null</c> si la pila no tiene limite.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public int? CapacidadMaxima => _capacidadMaxima;

    /// <summary>Coloca un elemento en la cima.</summary>
    /// <remarks>Tiempo O(1), espacio O(1) (un nodo nuevo).</remarks>
    /// <param name="elemento">Elemento a apilar.</param>
    /// <exception cref="DesbordamientoException">Si la pila ya tiene <see cref="CapacidadMaxima"/> elementos.</exception>
    public void Apilar(T elemento)
    {
        if (_capacidadMaxima is int maximo && _contar >= maximo)
        {
            throw new DesbordamientoException($"La pila alcanzo su capacidad maxima de {maximo} elementos.");
        }

        _cima = new Nodo(elemento, _cima);
        _contar++;
        _version++;
    }

    /// <summary>Retira y devuelve el elemento de la cima.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    /// <returns>El elemento que estaba en la cima.</returns>
    /// <exception cref="EstructuraVaciaException">Si la pila esta vacia.</exception>
    public T Desapilar()
    {
        Nodo nodo = _cima ?? throw new EstructuraVaciaException("No se puede desapilar: la pila esta vacia.");
        T valor = nodo.Valor;
        _cima = nodo.Abajo;
        nodo.Abajo = null;
        nodo.Valor = default!;
        _contar--;
        _version++;
        return valor;
    }

    /// <summary>Devuelve el elemento de la cima sin retirarlo.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    /// <returns>El elemento de la cima.</returns>
    /// <exception cref="EstructuraVaciaException">Si la pila esta vacia.</exception>
    public T VerCima() => (_cima ?? throw new EstructuraVaciaException("No se puede ver la cima: la pila esta vacia.")).Valor;

    /// <summary>Elimina todos los elementos soltando la referencia a la cima.</summary>
    /// <remarks>
    /// Tiempo O(1), espacio O(1). Los nodos quedan inalcanzables desde la pila y el recolector de
    /// basura los libera; no hace falta recorrerlos porque ningun nodo apunta hacia arriba.
    /// </remarks>
    public void Limpiar()
    {
        _cima = null;
        _contar = 0;
        _version++;
    }

    /// <summary>Recorre los elementos desde la cima hacia el fondo.</summary>
    /// <remarks>
    /// Tiempo O(n) para el recorrido completo, espacio O(1).
    /// Lanza <see cref="InvalidOperationException"/> si la pila se modifica durante el recorrido.
    /// </remarks>
    /// <returns>Enumerador de los elementos.</returns>
    public IEnumerator<T> GetEnumerator()
    {
        int versionInicial = _version;
        Nodo? actual = _cima;
        while (true)
        {
            if (versionInicial != _version)
            {
                throw new InvalidOperationException("La pila se modifico durante el recorrido.");
            }

            if (actual is null)
            {
                yield break;
            }

            T valor = actual.Valor;
            actual = actual.Abajo;
            yield return valor;
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Nodo simple de la pila: valor y referencia al nodo de abajo.</summary>
    private sealed class Nodo
    {
        public Nodo(T valor, Nodo? abajo)
        {
            Valor = valor;
            Abajo = abajo;
        }

        public T Valor { get; set; }

        public Nodo? Abajo { get; set; }
    }
}
