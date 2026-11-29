using System.Collections;
using System.Diagnostics.CodeAnalysis;
using Logistica.Estructuras.Excepciones;

namespace Logistica.Estructuras.Lineales;

/// <summary>
/// Lista doblemente enlazada generica construida con <see cref="NodoLista{T}"/> propios y
/// referencias a <see cref="Cabeza"/> (primer nodo) y <see cref="Cola"/> (ultimo nodo).
/// </summary>
/// <remarks>
/// <para>Espacio total: O(n); cada nodo guarda el valor y dos referencias.</para>
/// <para>
/// Al desenlazar un nodo se anulan sus referencias <c>Siguiente</c>/<c>Anterior</c>: asi el nodo
/// retirado no mantiene vivos a sus antiguos vecinos (ni la lista a el) y el recolector de basura
/// puede liberarlo en cuanto nadie mas lo use.
/// </para>
/// <para>El recorrido con <c>foreach</c> lanza <see cref="InvalidOperationException"/> si la lista se modifica durante el recorrido.</para>
/// </remarks>
/// <typeparam name="T">Tipo de los elementos.</typeparam>
public sealed class ListaEnlazada<T> : IEnumerable<T>
{
    private int _contar;
    private int _version;

    /// <summary>Primer nodo de la lista, o <c>null</c> si esta vacia.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public NodoLista<T>? Cabeza { get; private set; }

    /// <summary>Ultimo nodo de la lista, o <c>null</c> si esta vacia.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public NodoLista<T>? Cola { get; private set; }

    /// <summary>Numero de elementos.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public int Contar => _contar;

    /// <summary>Indica si la lista no contiene elementos.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public bool EstaVacia => _contar == 0;

    /// <summary>Agrega un elemento antes de la cabeza.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    /// <param name="valor">Valor a agregar.</param>
    public void AgregarAlInicio(T valor)
    {
        var nuevo = new NodoLista<T>(valor);
        if (Cabeza is null)
        {
            Cabeza = nuevo;
            Cola = nuevo;
        }
        else
        {
            nuevo.Siguiente = Cabeza;
            Cabeza.Anterior = nuevo;
            Cabeza = nuevo;
        }

        _contar++;
        _version++;
    }

    /// <summary>Agrega un elemento despues de la cola.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    /// <param name="valor">Valor a agregar.</param>
    public void AgregarAlFinal(T valor)
    {
        var nuevo = new NodoLista<T>(valor);
        if (Cola is null)
        {
            Cabeza = nuevo;
            Cola = nuevo;
        }
        else
        {
            nuevo.Anterior = Cola;
            Cola.Siguiente = nuevo;
            Cola = nuevo;
        }

        _contar++;
        _version++;
    }

    /// <summary>Devuelve el valor de la cabeza sin retirarlo.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    /// <returns>El primer valor.</returns>
    /// <exception cref="EstructuraVaciaException">Si la lista esta vacia.</exception>
    public T VerPrimero() => (Cabeza ?? throw new EstructuraVaciaException()).Valor;

    /// <summary>Devuelve el valor de la cola sin retirarlo.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    /// <returns>El ultimo valor.</returns>
    /// <exception cref="EstructuraVaciaException">Si la lista esta vacia.</exception>
    public T VerUltimo() => (Cola ?? throw new EstructuraVaciaException()).Valor;

    /// <summary>Retira y devuelve el primer elemento.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    /// <returns>El valor que estaba en la cabeza.</returns>
    /// <exception cref="EstructuraVaciaException">Si la lista esta vacia.</exception>
    public T EliminarPrimero()
    {
        NodoLista<T> nodo = Cabeza ?? throw new EstructuraVaciaException();
        T valor = nodo.Valor;
        Desenlazar(nodo);
        return valor;
    }

    /// <summary>Retira y devuelve el ultimo elemento.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    /// <returns>El valor que estaba en la cola.</returns>
    /// <exception cref="EstructuraVaciaException">Si la lista esta vacia.</exception>
    public T EliminarUltimo()
    {
        NodoLista<T> nodo = Cola ?? throw new EstructuraVaciaException();
        T valor = nodo.Valor;
        Desenlazar(nodo);
        return valor;
    }

    /// <summary>Indica si algun elemento es igual a <paramref name="valor"/> segun <see cref="EqualityComparer{T}.Default"/>.</summary>
    /// <remarks>Tiempo O(n), espacio O(1).</remarks>
    /// <param name="valor">Valor a buscar.</param>
    /// <returns><c>true</c> si se encontro.</returns>
    public bool Contiene(T valor) => BuscarNodo(valor) is not null;

    /// <summary>Devuelve el primer elemento (desde la cabeza) que cumple el predicado.</summary>
    /// <remarks>Tiempo O(n), espacio O(1).</remarks>
    /// <param name="predicado">Criterio de busqueda.</param>
    /// <returns>El primer elemento que cumple el criterio.</returns>
    /// <exception cref="ArgumentNullException">Si <paramref name="predicado"/> es <c>null</c>.</exception>
    /// <exception cref="ElementoNoEncontradoException">Si ningun elemento cumple el criterio.</exception>
    public T Buscar(Predicate<T> predicado)
    {
        if (IntentarBuscar(predicado, out T? encontrado))
        {
            return encontrado;
        }

        throw new ElementoNoEncontradoException();
    }

    /// <summary>Busca el primer elemento (desde la cabeza) que cumple el predicado, sin lanzar excepcion si no existe.</summary>
    /// <remarks>Tiempo O(n), espacio O(1).</remarks>
    /// <param name="predicado">Criterio de busqueda.</param>
    /// <param name="encontrado">Elemento encontrado; indefinido si devuelve <c>false</c>.</param>
    /// <returns><c>true</c> si algun elemento cumple el criterio.</returns>
    /// <exception cref="ArgumentNullException">Si <paramref name="predicado"/> es <c>null</c>.</exception>
    public bool IntentarBuscar(Predicate<T> predicado, [MaybeNullWhen(false)] out T encontrado)
    {
        ArgumentNullException.ThrowIfNull(predicado);
        for (NodoLista<T>? actual = Cabeza; actual is not null; actual = actual.Siguiente)
        {
            if (predicado(actual.Valor))
            {
                encontrado = actual.Valor;
                return true;
            }
        }

        encontrado = default;
        return false;
    }

    /// <summary>Elimina la primera aparicion (desde la cabeza) de <paramref name="valor"/>.</summary>
    /// <remarks>Tiempo O(n) (busqueda) + O(1) (desenlace), espacio O(1).</remarks>
    /// <param name="valor">Valor a eliminar, comparado con <see cref="EqualityComparer{T}.Default"/>.</param>
    /// <returns><c>true</c> si se elimino; <c>false</c> si no estaba.</returns>
    public bool Eliminar(T valor)
    {
        NodoLista<T>? nodo = BuscarNodo(valor);
        if (nodo is null)
        {
            return false;
        }

        Desenlazar(nodo);
        return true;
    }

    /// <summary>Elimina todos los elementos anulando los enlaces de cada nodo.</summary>
    /// <remarks>Tiempo O(n), espacio O(1).</remarks>
    public void Limpiar()
    {
        NodoLista<T>? actual = Cabeza;
        while (actual is not null)
        {
            NodoLista<T>? siguiente = actual.Siguiente;
            actual.Siguiente = null;
            actual.Anterior = null;
            actual = siguiente;
        }

        Cabeza = null;
        Cola = null;
        _contar = 0;
        _version++;
    }

    /// <summary>Devuelve un arreglo nuevo con los elementos de la cabeza a la cola.</summary>
    /// <remarks>Tiempo O(n), espacio O(n).</remarks>
    /// <returns>Copia de los elementos.</returns>
    public T[] ACopiaArreglo()
    {
        var copia = new T[_contar];
        int i = 0;
        for (NodoLista<T>? actual = Cabeza; actual is not null; actual = actual.Siguiente)
        {
            copia[i++] = actual.Valor;
        }

        return copia;
    }

    /// <summary>Recorre los elementos de la cabeza a la cola.</summary>
    /// <remarks>
    /// Tiempo O(n) para el recorrido completo, espacio O(1).
    /// Lanza <see cref="InvalidOperationException"/> si la lista se modifica durante el recorrido.
    /// </remarks>
    /// <returns>Enumerador de los elementos.</returns>
    public IEnumerator<T> GetEnumerator()
    {
        int versionInicial = _version;
        NodoLista<T>? actual = Cabeza;
        while (true)
        {
            if (versionInicial != _version)
            {
                throw new InvalidOperationException("La lista enlazada se modifico durante el recorrido.");
            }

            if (actual is null)
            {
                yield break;
            }

            T valor = actual.Valor;
            actual = actual.Siguiente;
            yield return valor;
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private NodoLista<T>? BuscarNodo(T valor)
    {
        EqualityComparer<T> comparador = EqualityComparer<T>.Default;
        for (NodoLista<T>? actual = Cabeza; actual is not null; actual = actual.Siguiente)
        {
            if (comparador.Equals(actual.Valor, valor))
            {
                return actual;
            }
        }

        return null;
    }

    private void Desenlazar(NodoLista<T> nodo)
    {
        if (nodo.Anterior is null)
        {
            Cabeza = nodo.Siguiente;
        }
        else
        {
            nodo.Anterior.Siguiente = nodo.Siguiente;
        }

        if (nodo.Siguiente is null)
        {
            Cola = nodo.Anterior;
        }
        else
        {
            nodo.Siguiente.Anterior = nodo.Anterior;
        }

        nodo.Siguiente = null;
        nodo.Anterior = null;
        _contar--;
        _version++;
    }
}
