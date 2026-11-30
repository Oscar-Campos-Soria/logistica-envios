using System.Collections;
using System.Diagnostics.CodeAnalysis;
using Logistica.Estructuras.Contratos;
using Logistica.Estructuras.Excepciones;
using Logistica.Estructuras.Lineales;

namespace Logistica.Estructuras.NoLineales.Arboles;

/// <summary>
/// Arbol binario de busqueda SIMPLE (sin balanceo). Existe como LINEA BASE para comparar contra
/// <see cref="ArbolAvl{TClave, TValor}"/> en el benchmark: con claves aleatorias su altura esperada es
/// O(log n), pero con claves ORDENADAS (guias consecutivas) cada clave queda como hijo derecho de la
/// anterior y el arbol degenera en una lista de altura n.
/// </summary>
/// <remarks>
/// <para>
/// Complejidad: busqueda, insercion y eliminacion O(h), con h = altura: O(log n) PROMEDIO con claves
/// aleatorias, O(n) PEOR CASO con claves ordenadas. Espacio O(n).
/// </para>
/// <para>
/// TODAS las operaciones son ITERATIVAS (la altura y los recorridos usan una <see cref="Pila{T}"/> propia):
/// un arbol degenerado de 100,000 nodos tendria 100,000 niveles y una version recursiva desbordaria la pila
/// de llamadas del proceso (StackOverflowException, que no se puede capturar). Espacio extra O(1) en
/// busqueda/insercion/eliminacion y O(h) en recorridos.
/// </para>
/// <para>Al eliminar, el nodo retirado se desenlaza y se anulan sus hijos, su clave y su valor.</para>
/// </remarks>
/// <typeparam name="TClave">Tipo de la clave (no nula).</typeparam>
/// <typeparam name="TValor">Tipo del valor.</typeparam>
public sealed class ArbolBinarioBusqueda<TClave, TValor> : IDiccionario<TClave, TValor>
    where TClave : notnull
{
    private readonly IComparer<TClave> _comparador;
    private Nodo? _raiz;
    private int _contar;
    private int _version;

    /// <summary>Crea un arbol vacio.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    /// <param name="comparador">
    /// Orden de las claves. Si es <c>null</c>: <see cref="StringComparer.Ordinal"/> cuando la clave es <c>string</c>
    /// (orden por codigo de caracter, independiente de la cultura y coherente con la igualdad de la tabla hash;
    /// el comparador por defecto de <c>string</c> depende de la cultura y puede considerar iguales cadenas distintas),
    /// y <see cref="Comparer{T}.Default"/> para cualquier otro tipo.
    /// </param>
    public ArbolBinarioBusqueda(IComparer<TClave>? comparador = null)
    {
        _comparador = comparador ?? ComparadorPorDefecto();
    }

    /// <summary>Numero de pares almacenados.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public int Contar => _contar;

    /// <summary>Indica si el arbol no contiene pares.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public bool EstaVacia => _contar == 0;

    /// <summary>Altura en niveles (0 vacio, 1 solo raiz). Se calcula recorriendo el arbol (los nodos no guardan altura).</summary>
    /// <remarks>Tiempo O(n), espacio O(h) de la pila propia (O(n) si el arbol degenero).</remarks>
    public int Altura
    {
        get
        {
            if (_raiz is null)
            {
                return 0;
            }

            int maxima = 0;
            var pendientes = new Pila<(Nodo Nodo, int Nivel)>();
            pendientes.Apilar((_raiz, 1));
            while (!pendientes.EstaVacia)
            {
                (Nodo nodo, int nivel) = pendientes.Desapilar();
                if (nivel > maxima)
                {
                    maxima = nivel;
                }

                if (nodo.Izquierdo is not null)
                {
                    pendientes.Apilar((nodo.Izquierdo, nivel + 1));
                }

                if (nodo.Derecho is not null)
                {
                    pendientes.Apilar((nodo.Derecho, nivel + 1));
                }
            }

            return maxima;
        }
    }

    /// <summary>Lectura: valor asociado. Escritura: inserta o reemplaza el valor.</summary>
    /// <remarks>Tiempo O(h): O(log n) promedio, O(n) peor caso; espacio O(1).</remarks>
    /// <param name="clave">Clave no nula.</param>
    /// <exception cref="ClaveNoEncontradaException">Al leer una clave inexistente.</exception>
    /// <exception cref="ArgumentNullException">Si la clave es <c>null</c>.</exception>
    public TValor this[TClave clave]
    {
        get => Obtener(clave);
        set => Insertar(clave, value, reemplazar: true);
    }

    /// <summary>Inserta un par nuevo como hoja (descenso iterativo).</summary>
    /// <remarks>Tiempo O(h): O(log n) promedio, O(n) peor caso; espacio O(1).</remarks>
    /// <param name="clave">Clave unica no nula.</param>
    /// <param name="valor">Valor asociado.</param>
    /// <exception cref="ClaveDuplicadaException">Si la clave ya existe.</exception>
    /// <exception cref="ArgumentNullException">Si la clave es <c>null</c>.</exception>
    public void Agregar(TClave clave, TValor valor) => Insertar(clave, valor, reemplazar: false);

    /// <summary>Devuelve el valor asociado (busqueda iterativa).</summary>
    /// <remarks>Tiempo O(h): O(log n) promedio, O(n) peor caso; espacio O(1).</remarks>
    /// <param name="clave">Clave no nula.</param>
    /// <returns>El valor asociado.</returns>
    /// <exception cref="ClaveNoEncontradaException">Si la clave no existe.</exception>
    /// <exception cref="ArgumentNullException">Si la clave es <c>null</c>.</exception>
    public TValor Obtener(TClave clave) =>
        (BuscarNodo(clave) ?? throw new ClaveNoEncontradaException($"La clave '{clave}' no existe en el arbol.")).Valor;

    /// <summary>Intenta obtener el valor asociado sin lanzar excepcion.</summary>
    /// <remarks>Tiempo O(h): O(log n) promedio, O(n) peor caso; espacio O(1).</remarks>
    /// <param name="clave">Clave no nula.</param>
    /// <param name="valor">Valor encontrado; indefinido si devuelve <c>false</c>.</param>
    /// <returns><c>true</c> si la clave existe.</returns>
    /// <exception cref="ArgumentNullException">Si la clave es <c>null</c>.</exception>
    public bool IntentarObtener(TClave clave, [MaybeNullWhen(false)] out TValor valor)
    {
        Nodo? nodo = BuscarNodo(clave);
        if (nodo is null)
        {
            valor = default;
            return false;
        }

        valor = nodo.Valor;
        return true;
    }

    /// <summary>Indica si la clave existe.</summary>
    /// <remarks>Tiempo O(h): O(log n) promedio, O(n) peor caso; espacio O(1).</remarks>
    /// <param name="clave">Clave no nula.</param>
    /// <returns><c>true</c> si la clave existe.</returns>
    /// <exception cref="ArgumentNullException">Si la clave es <c>null</c>.</exception>
    public bool Contiene(TClave clave) => BuscarNodo(clave) is not null;

    /// <summary>
    /// Elimina el par (iterativo). Casos: hoja, un hijo (el hijo sube) y dos hijos (se copia el sucesor
    /// inorden y se quita el sucesor, que tiene a lo mas un hijo derecho).
    /// </summary>
    /// <remarks>Tiempo O(h): O(log n) promedio, O(n) peor caso; espacio O(1).</remarks>
    /// <param name="clave">Clave no nula.</param>
    /// <returns><c>true</c> si se elimino; <c>false</c> si la clave no existia.</returns>
    /// <exception cref="ArgumentNullException">Si la clave es <c>null</c>.</exception>
    public bool Eliminar(TClave clave)
    {
        ValidarClave(clave);
        Nodo? padre = null;
        Nodo? actual = _raiz;
        while (actual is not null)
        {
            int comparacion = _comparador.Compare(clave, actual.Clave);
            if (comparacion == 0)
            {
                break;
            }

            padre = actual;
            actual = comparacion < 0 ? actual.Izquierdo : actual.Derecho;
        }

        if (actual is null)
        {
            return false;
        }

        if (actual.Izquierdo is not null && actual.Derecho is not null)
        {
            // Dos hijos: buscar sucesor inorden (minimo del subarbol derecho) y su padre.
            Nodo padreSucesor = actual;
            Nodo sucesor = actual.Derecho;
            while (sucesor.Izquierdo is not null)
            {
                padreSucesor = sucesor;
                sucesor = sucesor.Izquierdo;
            }

            actual.Clave = sucesor.Clave;
            actual.Valor = sucesor.Valor;
            padre = padreSucesor;
            actual = sucesor; // ahora hay que quitar al sucesor, que no tiene hijo izquierdo
        }

        // Hoja o un hijo: el hijo (o null) reemplaza al nodo en su padre.
        Nodo? hijo = actual.Izquierdo ?? actual.Derecho;
        if (padre is null)
        {
            _raiz = hijo;
        }
        else if (ReferenceEquals(padre.Izquierdo, actual))
        {
            padre.Izquierdo = hijo;
        }
        else
        {
            padre.Derecho = hijo;
        }

        actual.Izquierdo = null;
        actual.Derecho = null;
        actual.Clave = default!;
        actual.Valor = default!;
        _contar--;
        _version++;
        return true;
    }

    /// <summary>Devuelve la clave menor.</summary>
    /// <remarks>Tiempo O(h), espacio O(1).</remarks>
    /// <returns>La clave minima.</returns>
    /// <exception cref="EstructuraVaciaException">Si el arbol esta vacio.</exception>
    public TClave Minimo()
    {
        Nodo nodo = _raiz ?? throw new EstructuraVaciaException("El arbol esta vacio: no hay minimo.");
        while (nodo.Izquierdo is not null)
        {
            nodo = nodo.Izquierdo;
        }

        return nodo.Clave;
    }

    /// <summary>Devuelve la clave mayor.</summary>
    /// <remarks>Tiempo O(h), espacio O(1).</remarks>
    /// <returns>La clave maxima.</returns>
    /// <exception cref="EstructuraVaciaException">Si el arbol esta vacio.</exception>
    public TClave Maximo()
    {
        Nodo nodo = _raiz ?? throw new EstructuraVaciaException("El arbol esta vacio: no hay maximo.");
        while (nodo.Derecho is not null)
        {
            nodo = nodo.Derecho;
        }

        return nodo.Clave;
    }

    /// <summary>Claves en orden ascendente (inorden iterativo).</summary>
    /// <remarks>Tiempo O(n), espacio O(n) del arreglo + O(h) de la pila.</remarks>
    /// <returns>Arreglo nuevo con las claves.</returns>
    public TClave[] Claves()
    {
        var claves = new TClave[_contar];
        int i = 0;
        foreach (ParClaveValor<TClave, TValor> par in this)
        {
            claves[i++] = par.Clave;
        }

        return claves;
    }

    /// <summary>Valores en el orden ascendente de sus claves.</summary>
    /// <remarks>Tiempo O(n), espacio O(n) del arreglo + O(h) de la pila.</remarks>
    /// <returns>Arreglo nuevo con los valores.</returns>
    public TValor[] Valores()
    {
        var valores = new TValor[_contar];
        int i = 0;
        foreach (ParClaveValor<TClave, TValor> par in this)
        {
            valores[i++] = par.Valor;
        }

        return valores;
    }

    /// <summary>Elimina todos los pares soltando la raiz.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public void Limpiar()
    {
        _raiz = null;
        _contar = 0;
        _version++;
    }

    /// <summary>
    /// Verifica el orden de ABB estricto (el inorden debe ser estrictamente creciente) y que
    /// <see cref="Contar"/> coincida con los nodos. Pensado para pruebas.
    /// </summary>
    /// <remarks>Tiempo O(n), espacio O(h).</remarks>
    /// <exception cref="InvarianteVioladaException">Si alguna invariante no se cumple.</exception>
    public void ValidarInvariantes()
    {
        int nodos = 0;
        bool hayAnterior = false;
        TClave anterior = default!;
        foreach (ParClaveValor<TClave, TValor> par in this)
        {
            if (hayAnterior && _comparador.Compare(anterior, par.Clave) >= 0)
            {
                throw new InvarianteVioladaException($"Orden ABB roto: '{anterior}' aparece antes de '{par.Clave}' en el inorden.");
            }

            anterior = par.Clave;
            hayAnterior = true;
            nodos++;
        }

        if (nodos != _contar)
        {
            throw new InvarianteVioladaException($"Contar = {_contar} pero el arbol tiene {nodos} nodos.");
        }
    }

    /// <summary>Recorre los pares en orden ascendente (inorden iterativo con <see cref="Pila{T}"/> propia).</summary>
    /// <remarks>
    /// Tiempo O(n) para el recorrido completo, espacio O(h).
    /// Lanza <see cref="InvalidOperationException"/> si el arbol se modifica durante el recorrido.
    /// </remarks>
    /// <returns>Enumerador de pares ordenados.</returns>
    public IEnumerator<ParClaveValor<TClave, TValor>> GetEnumerator()
    {
        int versionInicial = _version;
        var pila = new Pila<Nodo>();
        Nodo? actual = _raiz;
        while (actual is not null || !pila.EstaVacia)
        {
            while (actual is not null)
            {
                pila.Apilar(actual);
                actual = actual.Izquierdo;
            }

            Nodo nodo = pila.Desapilar();
            yield return new ParClaveValor<TClave, TValor>(nodo.Clave, nodo.Valor);
            if (versionInicial != _version)
            {
                throw new InvalidOperationException("El arbol se modifico durante el recorrido.");
            }

            actual = nodo.Derecho;
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private void Insertar(TClave clave, TValor valor, bool reemplazar)
    {
        ValidarClave(clave);
        if (_raiz is null)
        {
            _raiz = new Nodo(clave, valor);
            _contar++;
            _version++;
            return;
        }

        Nodo actual = _raiz;
        while (true)
        {
            int comparacion = _comparador.Compare(clave, actual.Clave);
            if (comparacion == 0)
            {
                if (!reemplazar)
                {
                    throw new ClaveDuplicadaException($"La clave '{clave}' ya existe en el arbol.");
                }

                actual.Valor = valor;
                _version++;
                return;
            }

            Nodo? siguiente = comparacion < 0 ? actual.Izquierdo : actual.Derecho;
            if (siguiente is null)
            {
                var nuevo = new Nodo(clave, valor);
                if (comparacion < 0)
                {
                    actual.Izquierdo = nuevo;
                }
                else
                {
                    actual.Derecho = nuevo;
                }

                _contar++;
                _version++;
                return;
            }

            actual = siguiente;
        }
    }

    private Nodo? BuscarNodo(TClave clave)
    {
        ValidarClave(clave);
        Nodo? actual = _raiz;
        while (actual is not null)
        {
            int comparacion = _comparador.Compare(clave, actual.Clave);
            if (comparacion == 0)
            {
                return actual;
            }

            actual = comparacion < 0 ? actual.Izquierdo : actual.Derecho;
        }

        return null;
    }

    private static IComparer<TClave> ComparadorPorDefecto() =>
        typeof(TClave) == typeof(string) ? (IComparer<TClave>)(object)StringComparer.Ordinal : Comparer<TClave>.Default;

    private static void ValidarClave(TClave clave)
    {
        if (clave is null)
        {
            throw new ArgumentNullException(nameof(clave));
        }
    }

    /// <summary>Nodo del ABB simple: clave, valor y dos hijos (sin altura).</summary>
    private sealed class Nodo
    {
        public Nodo(TClave clave, TValor valor)
        {
            Clave = clave;
            Valor = valor;
        }

        public TClave Clave { get; set; }

        public TValor Valor { get; set; }

        public Nodo? Izquierdo { get; set; }

        public Nodo? Derecho { get; set; }
    }
}
