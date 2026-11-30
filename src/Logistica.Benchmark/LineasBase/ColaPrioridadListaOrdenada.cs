using Logistica.Estructuras.Excepciones;

namespace Logistica.Benchmark.LineasBase;

/// <summary>
/// LINEA BASE de comparacion para la cola de prioridad: lista enlazada simple mantenida ORDENADA por prioridad.
/// Encolar recorre la lista hasta el lugar del elemento (O(n)); desencolar quita la cabeza (O(1)). Encolar n elementos
/// cuesta O(n^2) en total contra O(n log n) del monticulo. Estable: a igual prioridad inserta despues de los iguales.
/// </summary>
/// <typeparam name="TElemento">Tipo del elemento.</typeparam>
/// <typeparam name="TPrioridad">Tipo de la prioridad.</typeparam>
public sealed class ColaPrioridadListaOrdenada<TElemento, TPrioridad>
{
    private readonly IComparer<TPrioridad> _comparador;
    private Nodo? _cabeza;

    /// <summary>Crea la cola vacia.</summary>
    /// <param name="comparador">Orden de las prioridades (la menor sale primero).</param>
    public ColaPrioridadListaOrdenada(IComparer<TPrioridad> comparador)
    {
        _comparador = comparador ?? throw new ArgumentNullException(nameof(comparador));
    }

    /// <summary>Elementos en la cola.</summary>
    public int Contar { get; private set; }

    /// <summary>Inserta en orden. O(n).</summary>
    /// <param name="elemento">Elemento.</param>
    /// <param name="prioridad">Prioridad.</param>
    public void Encolar(TElemento elemento, TPrioridad prioridad)
    {
        var nuevo = new Nodo(elemento, prioridad);
        if (_cabeza is null || _comparador.Compare(prioridad, _cabeza.Prioridad) < 0)
        {
            nuevo.Siguiente = _cabeza;
            _cabeza = nuevo;
        }
        else
        {
            Nodo actual = _cabeza;
            while (actual.Siguiente is not null && _comparador.Compare(actual.Siguiente.Prioridad, prioridad) <= 0)
            {
                actual = actual.Siguiente;
            }

            nuevo.Siguiente = actual.Siguiente;
            actual.Siguiente = nuevo;
        }

        Contar++;
    }

    /// <summary>Quita la cabeza (la menor prioridad). O(1).</summary>
    /// <returns>El elemento.</returns>
    /// <exception cref="EstructuraVaciaException">Si esta vacia.</exception>
    public TElemento Desencolar()
    {
        Nodo cabeza = _cabeza ?? throw new EstructuraVaciaException("La lista ordenada esta vacia.");
        _cabeza = cabeza.Siguiente;
        cabeza.Siguiente = null;
        Contar--;
        return cabeza.Elemento;
    }

    private sealed class Nodo
    {
        public Nodo(TElemento elemento, TPrioridad prioridad)
        {
            Elemento = elemento;
            Prioridad = prioridad;
        }

        public TElemento Elemento { get; }

        public TPrioridad Prioridad { get; }

        public Nodo? Siguiente { get; set; }
    }
}
