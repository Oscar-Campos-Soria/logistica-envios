using System.Collections;
using System.Diagnostics.CodeAnalysis;
using Logistica.Estructuras.Contratos;
using Logistica.Estructuras.Excepciones;

namespace Logistica.Estructuras.Lineales;

/// <summary>
/// Cola FIFO sobre un ARREGLO FIJO usado de forma circular (buffer en anillo). <c>_frente</c> apunta al
/// elemento mas antiguo y <c>_final</c> a la siguiente casilla libre; ambos avanzan con aritmetica modulo
/// la capacidad, asi que al llegar al final del arreglo "dan la vuelta" a la posicion 0 y reutilizan las
/// casillas que ya se liberaron, sin desplazar elementos.
/// </summary>
/// <remarks>
/// <para>Todas las operaciones son O(1) en tiempo. Espacio O(capacidad), reservado completo en el constructor
/// (no hay asignaciones de memoria al encolar). La capacidad NO crece: al llenarse, <see cref="Encolar"/>
/// lanza <see cref="DesbordamientoException"/> (tope duro, util para aplicar contrapresion).</para>
/// <para>Se lleva un contador explicito <c>_contar</c> para distinguir "llena" de "vacia" (en ambas
/// <c>_frente == _final</c>).</para>
/// <para>Al desencolar, la casilla liberada se pone en <c>default</c> para no retener la referencia.</para>
/// <para>El recorrido va del frente al final y lanza <see cref="InvalidOperationException"/> si la cola se modifica durante el.</para>
/// </remarks>
/// <typeparam name="T">Tipo de los elementos.</typeparam>
public sealed class ColaCircular<T> : ICola<T>
{
    private readonly T[] _elementos;
    private int _frente;
    private int _final;
    private int _contar;
    private int _version;

    /// <summary>Crea una cola vacia con capacidad fija.</summary>
    /// <remarks>Tiempo O(capacidad) (el runtime inicializa el arreglo), espacio O(capacidad).</remarks>
    /// <param name="capacidad">Numero maximo de elementos; debe ser mayor que 0.</param>
    /// <exception cref="ArgumentOutOfRangeException">Si <paramref name="capacidad"/> es menor o igual a 0.</exception>
    public ColaCircular(int capacidad)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacidad);
        _elementos = new T[capacidad];
    }

    /// <summary>Numero maximo de elementos (fijo).</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public int Capacidad => _elementos.Length;

    /// <summary>Numero de elementos en la cola.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public int Contar => _contar;

    /// <summary>Indica si la cola no contiene elementos.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public bool EstaVacia => _contar == 0;

    /// <summary>Indica si la cola alcanzo su capacidad.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public bool EstaLlena => _contar == _elementos.Length;

    /// <summary>Casilla del arreglo donde esta el frente (la siguiente en salir); el final es (frente + Contar) mod Capacidad.</summary>
    /// <remarks>Tiempo O(1), espacio O(1). Sirve para dibujar el anillo; no cambia el comportamiento FIFO.</remarks>
    public int IndiceFrente => _frente;

    /// <summary>Indice de la casilla donde se escribira el siguiente elemento: (frente + contar) mod capacidad.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public int IndiceFinal => _final;

    /// <summary>
    /// Copia de las casillas internas en su posicion real (para trazas y pruebas de escritorio); las casillas libres
    /// valen <c>default</c> porque se limpian al desencolar.
    /// </summary>
    /// <remarks>Tiempo O(capacidad), espacio O(capacidad).</remarks>
    /// <returns>Arreglo nuevo del tamano de la capacidad.</returns>
    public T[] Casillas() => (T[])_elementos.Clone();

    /// <summary>Escribe el elemento en <c>_final</c> y avanza <c>_final</c> de forma circular.</summary>
    /// <remarks>Tiempo O(1), espacio O(1) (no reserva memoria).</remarks>
    /// <param name="elemento">Elemento a encolar.</param>
    /// <exception cref="DesbordamientoException">Si la cola esta llena.</exception>
    public void Encolar(T elemento)
    {
        if (EstaLlena)
        {
            throw new DesbordamientoException($"La cola circular esta llena (capacidad {Capacidad}).");
        }

        _elementos[_final] = elemento;
        _final = Avanzar(_final);
        _contar++;
        _version++;
    }

    /// <summary>Lee el elemento en <c>_frente</c>, limpia la casilla y avanza <c>_frente</c> de forma circular.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    /// <returns>El elemento mas antiguo.</returns>
    /// <exception cref="EstructuraVaciaException">Si la cola esta vacia.</exception>
    public T Desencolar()
    {
        if (_contar == 0)
        {
            throw new EstructuraVaciaException("No se puede desencolar: la cola circular esta vacia.");
        }

        return Retirar();
    }

    /// <summary>Intenta retirar el elemento del frente sin lanzar excepcion.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    /// <param name="elemento">Elemento retirado; indefinido si devuelve <c>false</c>.</param>
    /// <returns><c>true</c> si habia un elemento.</returns>
    public bool IntentarDesencolar([MaybeNullWhen(false)] out T elemento)
    {
        if (_contar == 0)
        {
            elemento = default;
            return false;
        }

        elemento = Retirar();
        return true;
    }

    /// <summary>Devuelve el elemento del frente sin retirarlo.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    /// <returns>El elemento mas antiguo.</returns>
    /// <exception cref="EstructuraVaciaException">Si la cola esta vacia.</exception>
    public T VerFrente()
    {
        if (_contar == 0)
        {
            throw new EstructuraVaciaException("No se puede ver el frente: la cola circular esta vacia.");
        }

        return _elementos[_frente];
    }

    /// <summary>Elimina todos los elementos poniendo en <c>default</c> las casillas ocupadas. Conserva la capacidad.</summary>
    /// <remarks>Tiempo O(n), con n = <see cref="Contar"/>; espacio O(1).</remarks>
    public void Limpiar()
    {
        for (int k = 0, i = _frente; k < _contar; k++, i = Avanzar(i))
        {
            _elementos[i] = default!;
        }

        _frente = 0;
        _final = 0;
        _contar = 0;
        _version++;
    }

    /// <summary>Recorre del frente al final.</summary>
    /// <remarks>Tiempo O(n), espacio O(1). Lanza <see cref="InvalidOperationException"/> si la cola se modifica durante el recorrido.</remarks>
    /// <returns>Enumerador de los elementos.</returns>
    public IEnumerator<T> GetEnumerator()
    {
        int versionInicial = _version;
        for (int k = 0, i = _frente; k < _contar; k++, i = Avanzar(i))
        {
            yield return _elementos[i];
            if (versionInicial != _version)
            {
                throw new InvalidOperationException("La cola circular se modifico durante el recorrido.");
            }
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private T Retirar()
    {
        T elemento = _elementos[_frente];
        _elementos[_frente] = default!;
        _frente = Avanzar(_frente);
        _contar--;
        _version++;
        return elemento;
    }

    /// <summary>
    /// Siguiente indice con vuelta al inicio: <c>(i + 1) mod capacidad</c>. Como i siempre esta en [0, capacidad),
    /// el modulo se reduce a una comparacion (equivale a <c>(i + 1) % capacidad</c> pero evita una division entera).
    /// </summary>
    private int Avanzar(int indice) => indice + 1 == _elementos.Length ? 0 : indice + 1;
}
