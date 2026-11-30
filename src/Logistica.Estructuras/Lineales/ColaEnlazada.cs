using System.Collections;
using System.Diagnostics.CodeAnalysis;
using Logistica.Estructuras.Contratos;
using Logistica.Estructuras.Excepciones;

namespace Logistica.Estructuras.Lineales;

/// <summary>
/// Cola FIFO sin limite sobre nodos enlazados simples propios, con referencias al <c>_frente</c> (se retira)
/// y al <c>_final</c> (se agrega). Mantener la referencia al final es lo que hace O(1) a <see cref="Encolar"/>.
/// </summary>
/// <remarks>
/// <para>Todas las operaciones son O(1) en tiempo. Espacio O(n): cada elemento ocupa un objeto nodo
/// (encabezado de objeto + el valor + una referencia al siguiente), reservado al encolar.</para>
/// <para>Al desencolar, el nodo retirado se desenlaza (su <c>Siguiente</c> y su valor se anulan).</para>
/// <para>El recorrido va del frente al final y lanza <see cref="InvalidOperationException"/> si la cola se modifica durante el.</para>
/// </remarks>
/// <typeparam name="T">Tipo de los elementos.</typeparam>
public sealed class ColaEnlazada<T> : ICola<T>
{
    private Nodo? _frente;
    private Nodo? _final;
    private int _contar;
    private int _version;

    /// <summary>Numero de elementos en la cola.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public int Contar => _contar;

    /// <summary>Indica si la cola no contiene elementos.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public bool EstaVacia => _contar == 0;

    /// <summary>Enlaza un nodo nuevo despues del final.</summary>
    /// <remarks>Tiempo O(1), espacio O(1) (un nodo).</remarks>
    /// <param name="elemento">Elemento a encolar.</param>
    public void Encolar(T elemento)
    {
        var nuevo = new Nodo(elemento);
        if (_final is null)
        {
            _frente = nuevo;
        }
        else
        {
            _final.Siguiente = nuevo;
        }

        _final = nuevo;
        _contar++;
        _version++;
    }

    /// <summary>Retira el nodo del frente y lo desenlaza.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    /// <returns>El elemento mas antiguo.</returns>
    /// <exception cref="EstructuraVaciaException">Si la cola esta vacia.</exception>
    public T Desencolar()
    {
        if (_frente is null)
        {
            throw new EstructuraVaciaException("No se puede desencolar: la cola enlazada esta vacia.");
        }

        return Retirar(_frente);
    }

    /// <summary>Intenta retirar el elemento del frente sin lanzar excepcion.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    /// <param name="elemento">Elemento retirado; indefinido si devuelve <c>false</c>.</param>
    /// <returns><c>true</c> si habia un elemento.</returns>
    public bool IntentarDesencolar([MaybeNullWhen(false)] out T elemento)
    {
        if (_frente is null)
        {
            elemento = default;
            return false;
        }

        elemento = Retirar(_frente);
        return true;
    }

    /// <summary>Devuelve el elemento del frente sin retirarlo.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    /// <returns>El elemento mas antiguo.</returns>
    /// <exception cref="EstructuraVaciaException">Si la cola esta vacia.</exception>
    public T VerFrente() =>
        (_frente ?? throw new EstructuraVaciaException("No se puede ver el frente: la cola enlazada esta vacia.")).Valor;

    /// <summary>Elimina todos los elementos soltando las referencias de frente y final.</summary>
    /// <remarks>Tiempo O(1), espacio O(1): los nodos quedan inalcanzables y los libera el recolector de basura.</remarks>
    public void Limpiar()
    {
        _frente = null;
        _final = null;
        _contar = 0;
        _version++;
    }

    /// <summary>Recorre del frente al final.</summary>
    /// <remarks>Tiempo O(n), espacio O(1). Lanza <see cref="InvalidOperationException"/> si la cola se modifica durante el recorrido.</remarks>
    /// <returns>Enumerador de los elementos.</returns>
    public IEnumerator<T> GetEnumerator()
    {
        int versionInicial = _version;
        for (Nodo? actual = _frente; actual is not null; actual = actual.Siguiente)
        {
            yield return actual.Valor;
            if (versionInicial != _version)
            {
                throw new InvalidOperationException("La cola enlazada se modifico durante el recorrido.");
            }
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private T Retirar(Nodo nodo)
    {
        T valor = nodo.Valor;
        _frente = nodo.Siguiente;
        if (_frente is null)
        {
            _final = null;
        }

        nodo.Siguiente = null;
        nodo.Valor = default!;
        _contar--;
        _version++;
        return valor;
    }

    /// <summary>Nodo simple: valor y referencia al siguiente (hacia el final).</summary>
    private sealed class Nodo
    {
        public Nodo(T valor)
        {
            Valor = valor;
        }

        public T Valor { get; set; }

        public Nodo? Siguiente { get; set; }
    }
}
