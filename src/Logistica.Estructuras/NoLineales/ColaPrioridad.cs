using System.Diagnostics.CodeAnalysis;
using Logistica.Estructuras.Contratos;
using Logistica.Estructuras.Excepciones;

namespace Logistica.Estructuras.NoLineales;

/// <summary>
/// Cola de prioridad implementada como MONTICULO BINARIO MINIMO sobre un arreglo propio
/// redimensionable. El arbol binario completo se guarda por niveles en el arreglo:
/// para la posicion <c>i</c>, hijo izquierdo <c>2i + 1</c>, hijo derecho <c>2i + 2</c>
/// y padre <c>(i - 1) / 2</c>. En la raiz (posicion 0) siempre esta el elemento de menor prioridad
/// segun el comparador (para un monticulo maximo basta inyectar un comparador invertido).
/// </summary>
/// <remarks>
/// <para>
/// ESTABLE (FIFO a igual prioridad): cada elemento recibe al encolarse un numero de secuencia
/// <c>long</c> creciente que se usa como desempate. Asi, dos pedidos con la misma prioridad se
/// atienden en orden de llegada, requisito del despacho. Un monticulo binario por si solo NO es estable.
/// </para>
/// <para>Espacio total: O(n); la capacidad del arreglo nunca supera 2n (salvo la capacidad inicial de 4).</para>
/// <para>
/// Tras cada <see cref="Desencolar"/> la ultima casilla ocupada se pone en <c>default</c> para no
/// retener referencias a objetos que ya salieron de la cola (liberacion de memoria con GC).
/// </para>
/// </remarks>
/// <typeparam name="TElemento">Tipo de los elementos.</typeparam>
/// <typeparam name="TPrioridad">Tipo de la prioridad.</typeparam>
public sealed class ColaPrioridad<TElemento, TPrioridad> : IColaPrioridad<TElemento, TPrioridad>
{
    private const int CapacidadInicial = 4;

    private readonly IComparer<TPrioridad> _comparador;
    private Entrada[] _monticulo;
    private int _contar;
    private long _siguienteSecuencia;

    /// <summary>Crea una cola vacia.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    /// <param name="comparador">Comparador de prioridades; si es <c>null</c> se usa <see cref="Comparer{T}.Default"/>.</param>
    public ColaPrioridad(IComparer<TPrioridad>? comparador = null)
    {
        _comparador = comparador ?? Comparer<TPrioridad>.Default;
        _monticulo = new Entrada[CapacidadInicial];
    }

    /// <summary>
    /// Crea una cola con los pares indicados construyendo el monticulo de abajo hacia arriba
    /// (heapify de Floyd): se hunde cada nodo interno desde el ultimo padre hasta la raiz.
    /// El orden del arreglo define el orden de llegada para el desempate FIFO.
    /// </summary>
    /// <remarks>
    /// Tiempo O(n): la mayoria de los nodos estan cerca de las hojas y se hunden pocos niveles
    /// (suma de alturas = O(n)), mejor que n inserciones O(n log n). Espacio O(n) (copia del arreglo).
    /// </remarks>
    /// <param name="elementos">Pares elemento-prioridad; el arreglo se copia, no se modifica.</param>
    /// <param name="comparador">Comparador de prioridades; si es <c>null</c> se usa <see cref="Comparer{T}.Default"/>.</param>
    /// <exception cref="ArgumentNullException">Si <paramref name="elementos"/> es <c>null</c>.</exception>
    public ColaPrioridad((TElemento Elemento, TPrioridad Prioridad)[] elementos, IComparer<TPrioridad>? comparador = null)
    {
        ArgumentNullException.ThrowIfNull(elementos);
        _comparador = comparador ?? Comparer<TPrioridad>.Default;
        int n = elementos.Length;
        _monticulo = new Entrada[n > CapacidadInicial ? n : CapacidadInicial];
        for (int i = 0; i < n; i++)
        {
            _monticulo[i] = new Entrada(elementos[i].Elemento, elementos[i].Prioridad, _siguienteSecuencia++);
        }

        _contar = n;
        for (int i = (n / 2) - 1; i >= 0; i--)
        {
            Hundir(i, _monticulo[i]);
        }
    }

    /// <summary>Numero de elementos en la cola.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public int Contar => _contar;

    /// <summary>Receptor opcional de la traza (<c>null</c> = sin traza, costo cero). Lo instala <see cref="TrazaColaPrioridad"/>.</summary>
    internal IRegistroMonticulo? RegistroMonticulo { get; set; }

    /// <summary>Indica si la cola no contiene elementos.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public bool EstaVacia => _contar == 0;

    /// <summary>Inserta un elemento al final del arreglo y lo hace flotar hasta su posicion.</summary>
    /// <remarks>
    /// Tiempo O(log n) (altura del arbol); O(n) solo cuando se duplica el arreglo, O(log n) amortizado.
    /// Espacio O(1) amortizado.
    /// </remarks>
    /// <param name="elemento">Elemento a insertar.</param>
    /// <param name="prioridad">Prioridad del elemento.</param>
    /// <exception cref="DesbordamientoException">Si ya no se puede crecer mas alla del tamano maximo de un arreglo .NET.</exception>
    public void Encolar(TElemento elemento, TPrioridad prioridad)
    {
        if (_contar == _monticulo.Length)
        {
            Crecer();
        }

        var entrada = new Entrada(elemento, prioridad, _siguienteSecuencia++);
        _contar++;
        if (RegistroMonticulo is not null)
        {
            _monticulo[_contar - 1] = entrada; // la traza empieza con el nuevo al final
            RegistroMonticulo.Iniciar(OperacionMonticulo.Encolar);
        }

        Flotar(_contar - 1, entrada);
        RegistroMonticulo?.Terminar();
    }

    /// <summary>
    /// Retira la raiz, coloca el ultimo elemento en su lugar y lo hunde hasta su posicion.
    /// La casilla que queda libre al final se pone en <c>default</c>.
    /// </summary>
    /// <remarks>Tiempo O(log n), espacio O(1).</remarks>
    /// <returns>El elemento de menor prioridad (el mas antiguo si hay empate).</returns>
    /// <exception cref="EstructuraVaciaException">Si la cola esta vacia.</exception>
    public TElemento Desencolar()
    {
        if (_contar == 0)
        {
            throw new EstructuraVaciaException("No se puede desencolar: la cola de prioridad esta vacia.");
        }

        return RetirarRaiz().Elemento;
    }

    /// <summary>Intenta retirar el elemento de menor prioridad sin lanzar excepcion.</summary>
    /// <remarks>Tiempo O(log n), espacio O(1).</remarks>
    /// <param name="elemento">Elemento retirado; indefinido si devuelve <c>false</c>.</param>
    /// <param name="prioridad">Prioridad del elemento retirado; indefinida si devuelve <c>false</c>.</param>
    /// <returns><c>true</c> si habia un elemento que retirar.</returns>
    public bool IntentarDesencolar([MaybeNullWhen(false)] out TElemento elemento, [MaybeNullWhen(false)] out TPrioridad prioridad)
    {
        if (_contar == 0)
        {
            elemento = default;
            prioridad = default;
            return false;
        }

        Entrada raiz = RetirarRaiz();
        elemento = raiz.Elemento;
        prioridad = raiz.Prioridad;
        return true;
    }

    /// <summary>Devuelve el elemento de la raiz sin retirarlo.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    /// <returns>El elemento de menor prioridad (el mas antiguo si hay empate).</returns>
    /// <exception cref="EstructuraVaciaException">Si la cola esta vacia.</exception>
    public TElemento VerFrente()
    {
        if (_contar == 0)
        {
            throw new EstructuraVaciaException("No se puede ver el frente: la cola de prioridad esta vacia.");
        }

        return _monticulo[0].Elemento;
    }

    /// <summary>Elimina todos los elementos poniendo en <c>default</c> cada casilla usada. Conserva la capacidad.</summary>
    /// <remarks>Tiempo O(n), espacio O(1).</remarks>
    public void Limpiar()
    {
        for (int i = 0; i < _contar; i++)
        {
            _monticulo[i] = default;
        }

        _contar = 0;
        _siguienteSecuencia = 0;
    }

    /// <summary>Copia del arreglo del monticulo por posicion. O(n).</summary>
    internal EntradaMonticulo<TElemento, TPrioridad>[] Instantanea()
    {
        var copia = new EntradaMonticulo<TElemento, TPrioridad>[_contar];
        for (int i = 0; i < _contar; i++)
        {
            copia[i] = new EntradaMonticulo<TElemento, TPrioridad>(_monticulo[i].Elemento, _monticulo[i].Prioridad);
        }

        return copia;
    }

    private Entrada RetirarRaiz()
    {
        RegistroMonticulo?.Iniciar(OperacionMonticulo.Desencolar);
        RegistroMonticulo?.Registrar(new PasoMonticulo(OperacionMonticulo.Desencolar, 0, _contar - 1, TipoPasoMonticulo.Intercambiar));
        Entrada raiz = _monticulo[0];
        _contar--;
        Entrada ultima = _monticulo[_contar];
        _monticulo[_contar] = default;
        if (_contar > 0)
        {
            Hundir(0, ultima);
        }

        RegistroMonticulo?.Terminar();
        return raiz;
    }

    /// <summary>Sube <paramref name="entrada"/> desde <paramref name="indice"/> mientras sea menor que su padre.</summary>
    private void Flotar(int indice, Entrada entrada)
    {
        while (indice > 0)
        {
            int padre = (indice - 1) / 2;
            RegistroMonticulo?.Registrar(new PasoMonticulo(OperacionMonticulo.Encolar, indice, padre, TipoPasoMonticulo.Comparar));
            if (!EsMenor(entrada, _monticulo[padre]))
            {
                break;
            }

            RegistroMonticulo?.Registrar(new PasoMonticulo(OperacionMonticulo.Encolar, indice, padre, TipoPasoMonticulo.Intercambiar));
            _monticulo[indice] = _monticulo[padre];
            indice = padre;
        }

        _monticulo[indice] = entrada;
    }

    /// <summary>Baja <paramref name="entrada"/> desde <paramref name="indice"/> mientras algun hijo sea menor.</summary>
    private void Hundir(int indice, Entrada entrada)
    {
        while (true)
        {
            int izquierdo = (2 * indice) + 1;
            if (izquierdo >= _contar)
            {
                break;
            }

            int derecho = izquierdo + 1;
            if (derecho < _contar)
            {
                RegistroMonticulo?.Registrar(new PasoMonticulo(OperacionMonticulo.Desencolar, derecho, izquierdo, TipoPasoMonticulo.Comparar));
            }

            int menor = derecho < _contar && EsMenor(_monticulo[derecho], _monticulo[izquierdo]) ? derecho : izquierdo;
            RegistroMonticulo?.Registrar(new PasoMonticulo(OperacionMonticulo.Desencolar, indice, menor, TipoPasoMonticulo.Comparar));
            if (!EsMenor(_monticulo[menor], entrada))
            {
                break;
            }

            RegistroMonticulo?.Registrar(new PasoMonticulo(OperacionMonticulo.Desencolar, indice, menor, TipoPasoMonticulo.Intercambiar));
            _monticulo[indice] = _monticulo[menor];
            indice = menor;
        }

        _monticulo[indice] = entrada;
    }

    /// <summary>Orden total: primero la prioridad; a igual prioridad, la secuencia de llegada (FIFO).</summary>
    private bool EsMenor(Entrada a, Entrada b)
    {
        int comparacion = _comparador.Compare(a.Prioridad, b.Prioridad);
        return comparacion != 0 ? comparacion < 0 : a.Secuencia < b.Secuencia;
    }

    private void Crecer()
    {
        int capacidadActual = _monticulo.Length;
        if (capacidadActual >= Array.MaxLength)
        {
            throw new DesbordamientoException("La cola de prioridad alcanzo el tamano maximo permitido por .NET.");
        }

        long duplicada = (long)capacidadActual * 2;
        var nuevo = new Entrada[duplicada > Array.MaxLength ? Array.MaxLength : (int)duplicada];
        for (int i = 0; i < _contar; i++)
        {
            nuevo[i] = _monticulo[i];
        }

        _monticulo = nuevo;
    }

    /// <summary>Casilla del monticulo: elemento, prioridad y numero de secuencia de llegada.</summary>
    private readonly record struct Entrada(TElemento Elemento, TPrioridad Prioridad, long Secuencia);
}
