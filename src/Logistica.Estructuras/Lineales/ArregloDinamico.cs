using System.Collections;
using Logistica.Estructuras.Excepciones;

namespace Logistica.Estructuras.Lineales;

/// <summary>
/// Arreglo dinamico generico implementado sobre un arreglo primitivo <c>T[]</c> propio.
/// Cuando el arreglo interno se llena, se reserva uno del doble de capacidad y se copian
/// los elementos (crecimiento geometrico), lo que da insercion al final en O(1) amortizado.
/// </summary>
/// <remarks>
/// <para>Espacio total: O(n); la capacidad nunca supera 2n (salvo la capacidad inicial).</para>
/// <para>
/// Liberacion de memoria: en .NET la memoria la libera el recolector de basura (GC), que solo
/// recoge objetos a los que nadie hace referencia. Si al eliminar un elemento la casilla del
/// arreglo interno conservara la referencia, el objeto seguiria "vivo" aunque ya no pertenezca
/// a la estructura (fuga logica de memoria). Por eso cada casilla liberada se sobrescribe con
/// <c>default</c>: es el equivalente a <c>free</c>/<c>delete</c> en un entorno con GC.
/// </para>
/// <para>
/// El recorrido con <c>foreach</c> lanza <see cref="InvalidOperationException"/> si la estructura
/// se modifica durante el recorrido (control por contador de version).
/// </para>
/// </remarks>
/// <typeparam name="T">Tipo de los elementos.</typeparam>
public sealed class ArregloDinamico<T> : IEnumerable<T>
{
    /// <summary>Capacidad que se usa cuando no se especifica otra.</summary>
    public const int CapacidadInicialPorDefecto = 4;

    private T[] _elementos;
    private int _contar;
    private int _version;

    /// <summary>Crea un arreglo vacio con capacidad <see cref="CapacidadInicialPorDefecto"/>.</summary>
    /// <remarks>Tiempo O(1), espacio O(1) (arreglo de 4 casillas).</remarks>
    public ArregloDinamico()
        : this(CapacidadInicialPorDefecto)
    {
    }

    /// <summary>Crea un arreglo vacio con la capacidad inicial indicada.</summary>
    /// <remarks>Tiempo O(c), espacio O(c), con c = capacidad inicial.</remarks>
    /// <param name="capacidadInicial">Capacidad inicial; debe ser mayor que 0.</param>
    /// <exception cref="ArgumentOutOfRangeException">Si <paramref name="capacidadInicial"/> es menor o igual a 0.</exception>
    public ArregloDinamico(int capacidadInicial)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacidadInicial);
        _elementos = new T[capacidadInicial];
    }

    /// <summary>Numero de elementos almacenados.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public int Contar => _contar;

    /// <summary>Numero de casillas reservadas en el arreglo interno.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public int Capacidad => _elementos.Length;

    /// <summary>Indica si el arreglo no contiene elementos.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public bool EstaVacia => _contar == 0;

    /// <summary>Obtiene o reemplaza el elemento en la posicion indicada.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    /// <param name="indice">Posicion en el rango [0, Contar).</param>
    /// <exception cref="ArgumentOutOfRangeException">Si el indice esta fuera de rango.</exception>
    public T this[int indice]
    {
        get
        {
            ValidarIndice(indice, _contar);
            return _elementos[indice];
        }
        set
        {
            ValidarIndice(indice, _contar);
            _elementos[indice] = value;
            _version++;
        }
    }

    /// <summary>Agrega un elemento al final.</summary>
    /// <remarks>
    /// Tiempo O(1) amortizado; O(n) en el peor caso, cuando se duplica la capacidad.
    /// Espacio O(1) amortizado; O(n) temporal al redimensionar.
    /// </remarks>
    /// <param name="elemento">Elemento a agregar.</param>
    /// <exception cref="DesbordamientoException">Si ya no se puede crecer mas alla del tamano maximo de un arreglo .NET.</exception>
    public void Agregar(T elemento)
    {
        if (_contar == _elementos.Length)
        {
            Crecer();
        }

        _elementos[_contar] = elemento;
        _contar++;
        _version++;
    }

    /// <summary>Inserta un elemento en la posicion indicada desplazando a la derecha los siguientes.</summary>
    /// <remarks>Tiempo O(n), espacio O(1) amortizado (O(n) temporal si hay que redimensionar).</remarks>
    /// <param name="indice">Posicion en el rango [0, Contar]; Contar equivale a agregar al final.</param>
    /// <param name="elemento">Elemento a insertar.</param>
    /// <exception cref="ArgumentOutOfRangeException">Si el indice esta fuera de rango.</exception>
    public void InsertarEn(int indice, T elemento)
    {
        ValidarIndice(indice, _contar + 1);
        if (_contar == _elementos.Length)
        {
            Crecer();
        }

        for (int i = _contar; i > indice; i--)
        {
            _elementos[i] = _elementos[i - 1];
        }

        _elementos[indice] = elemento;
        _contar++;
        _version++;
    }

    /// <summary>
    /// Elimina el elemento de la posicion indicada desplazando a la izquierda los siguientes.
    /// La ultima casilla ocupada queda en <c>default</c> para no retener la referencia.
    /// </summary>
    /// <remarks>Tiempo O(n), espacio O(1).</remarks>
    /// <param name="indice">Posicion en el rango [0, Contar).</param>
    /// <returns>El elemento eliminado.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Si el indice esta fuera de rango.</exception>
    public T EliminarEn(int indice)
    {
        ValidarIndice(indice, _contar);
        T eliminado = _elementos[indice];
        for (int i = indice; i < _contar - 1; i++)
        {
            _elementos[i] = _elementos[i + 1];
        }

        _contar--;
        _elementos[_contar] = default!;
        _version++;
        return eliminado;
    }

    /// <summary>Elimina todos los elementos y pone en <c>default</c> cada casilla usada. Conserva la capacidad.</summary>
    /// <remarks>Tiempo O(n), espacio O(1).</remarks>
    public void Limpiar()
    {
        for (int i = 0; i < _contar; i++)
        {
            _elementos[i] = default!;
        }

        _contar = 0;
        _version++;
    }

    /// <summary>Devuelve un arreglo nuevo con exactamente <see cref="Contar"/> elementos, en el mismo orden.</summary>
    /// <remarks>Tiempo O(n), espacio O(n).</remarks>
    /// <returns>Copia independiente de los elementos.</returns>
    public T[] ACopiaArreglo()
    {
        var copia = new T[_contar];
        for (int i = 0; i < _contar; i++)
        {
            copia[i] = _elementos[i];
        }

        return copia;
    }

    /// <summary>Recorre los elementos del indice 0 al ultimo.</summary>
    /// <remarks>
    /// Tiempo O(n) para el recorrido completo, espacio O(1).
    /// Lanza <see cref="InvalidOperationException"/> si la estructura se modifica durante el recorrido.
    /// </remarks>
    /// <returns>Enumerador de los elementos.</returns>
    public IEnumerator<T> GetEnumerator()
    {
        int versionInicial = _version;
        for (int i = 0; ; i++)
        {
            VerificarVersion(versionInicial);
            if (i >= _contar)
            {
                yield break;
            }

            yield return _elementos[i];
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private void Crecer()
    {
        int capacidadActual = _elementos.Length;
        if (capacidadActual >= Array.MaxLength)
        {
            throw new DesbordamientoException("El arreglo dinamico alcanzo el tamano maximo permitido por .NET.");
        }

        long duplicada = (long)capacidadActual * 2;
        int nuevaCapacidad = duplicada > Array.MaxLength ? Array.MaxLength : (int)duplicada;
        var nuevo = new T[nuevaCapacidad];
        for (int i = 0; i < _contar; i++)
        {
            nuevo[i] = _elementos[i];
        }

        _elementos = nuevo;
    }

    private void VerificarVersion(int versionInicial)
    {
        if (versionInicial != _version)
        {
            throw new InvalidOperationException("El arreglo dinamico se modifico durante el recorrido.");
        }
    }

    private static void ValidarIndice(int indice, int limiteExclusivo)
    {
        if (indice < 0 || indice >= limiteExclusivo)
        {
            throw new ArgumentOutOfRangeException(
                nameof(indice),
                indice,
                $"El indice debe estar en el rango [0, {limiteExclusivo}).");
        }
    }
}
