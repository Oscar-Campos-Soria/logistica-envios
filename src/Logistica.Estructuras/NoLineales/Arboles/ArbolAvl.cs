using System.Collections;
using System.Diagnostics.CodeAnalysis;
using Logistica.Estructuras.Contratos;
using Logistica.Estructuras.Excepciones;
using Logistica.Estructuras.Lineales;

namespace Logistica.Estructuras.NoLineales.Arboles;

/// <summary>
/// Arbol binario de busqueda AUTOBALANCEADO AVL (Adelson-Velsky y Landis, 1962) que funciona como
/// diccionario ordenado. En cada nodo, las alturas de sus dos subarboles difieren a lo mas en 1
/// (factor de balance en {-1, 0, 1}); si una insercion o eliminacion lo rompe, se restaura con una de
/// las 4 rotaciones: II (simple a la derecha), DD (simple a la izquierda), ID y DI (dobles).
/// </summary>
/// <remarks>
/// <para>
/// POR QUE AVL Y NO UN ABB SIMPLE: los numeros de guia se generan de forma CONSECUTIVA (GUIA-000001,
/// GUIA-000002, ...). Insertar claves ordenadas en un ABB sin balanceo hace que cada clave quede como hijo
/// derecho de la anterior: el arbol degenera en una lista enlazada de altura n y la busqueda pasa de
/// O(log n) a O(n). El AVL rota en cada insercion y mantiene la altura logaritmica sin importar el orden
/// de llegada. Ademas, frente a la tabla hash, conserva el ORDEN de las claves: permite minimo, maximo,
/// recorrido ordenado y consultas por rango en O(log n + k). La comparacion se mide en el benchmark
/// contra <see cref="ArbolBinarioBusqueda{TClave, TValor}"/>.
/// </para>
/// <para>
/// Complejidad: busqueda, insercion y eliminacion O(log n) GARANTIZADO (peor caso), porque la altura de un
/// AVL con n nodos cumple h &lt;= 1.44 * log2(n + 2). Espacio O(n) para los nodos; insercion y eliminacion
/// son RECURSIVAS y usan O(log n) de pila de llamadas (la busqueda es iterativa: O(1) de espacio).
/// </para>
/// <para>Al eliminar, el nodo retirado se desenlaza y se anulan sus hijos, su clave y su valor (no se retienen referencias).</para>
/// </remarks>
/// <typeparam name="TClave">Tipo de la clave (no nula).</typeparam>
/// <typeparam name="TValor">Tipo del valor.</typeparam>
public sealed class ArbolAvl<TClave, TValor> : IDiccionario<TClave, TValor>
    where TClave : notnull
{
    private readonly IComparer<TClave> _comparador;
    private NodoAvl<TClave, TValor>? _raiz;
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
    public ArbolAvl(IComparer<TClave>? comparador = null)
    {
        _comparador = comparador ?? ComparadorPorDefecto();
    }

    /// <summary>Numero de pares almacenados.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public int Contar => _contar;

    /// <summary>Indica si el arbol no contiene pares.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public bool EstaVacia => _contar == 0;

    /// <summary>Altura del arbol en niveles (0 si esta vacio, 1 si solo tiene raiz).</summary>
    /// <remarks>Tiempo O(1) (cada nodo guarda su altura), espacio O(1).</remarks>
    public int Altura => AlturaDe(_raiz);

    /// <summary>Lectura: valor asociado. Escritura: inserta o reemplaza el valor.</summary>
    /// <remarks>Lectura O(log n) iterativa, espacio O(1). Escritura O(log n), espacio O(log n) de recursion.</remarks>
    /// <param name="clave">Clave no nula.</param>
    /// <exception cref="ClaveNoEncontradaException">Al leer una clave inexistente.</exception>
    /// <exception cref="ArgumentNullException">Si la clave es <c>null</c>.</exception>
    public TValor this[TClave clave]
    {
        get => Obtener(clave);
        set
        {
            ValidarClave(clave);
            _raiz = Insertar(_raiz, clave, value, reemplazar: true);
            _version++;
        }
    }

    /// <summary>Inserta un par nuevo (recursivo) y rebalancea el camino de regreso a la raiz.</summary>
    /// <remarks>Tiempo O(log n) garantizado (a lo mas una rotacion simple o doble); espacio O(log n) de recursion.</remarks>
    /// <param name="clave">Clave unica no nula.</param>
    /// <param name="valor">Valor asociado.</param>
    /// <exception cref="ClaveDuplicadaException">Si la clave ya existe (el arbol no se modifica).</exception>
    /// <exception cref="ArgumentNullException">Si la clave es <c>null</c>.</exception>
    public void Agregar(TClave clave, TValor valor)
    {
        ValidarClave(clave);
        _raiz = Insertar(_raiz, clave, valor, reemplazar: false);
        _version++;
    }

    /// <summary>Devuelve el valor asociado (busqueda iterativa).</summary>
    /// <remarks>Tiempo O(log n) garantizado, espacio O(1).</remarks>
    /// <param name="clave">Clave no nula.</param>
    /// <returns>El valor asociado.</returns>
    /// <exception cref="ClaveNoEncontradaException">Si la clave no existe.</exception>
    /// <exception cref="ArgumentNullException">Si la clave es <c>null</c>.</exception>
    public TValor Obtener(TClave clave) =>
        (BuscarNodo(clave) ?? throw new ClaveNoEncontradaException($"La clave '{clave}' no existe en el arbol AVL.")).Valor;

    /// <summary>Intenta obtener el valor asociado sin lanzar excepcion (busqueda iterativa).</summary>
    /// <remarks>Tiempo O(log n) garantizado, espacio O(1).</remarks>
    /// <param name="clave">Clave no nula.</param>
    /// <param name="valor">Valor encontrado; indefinido si devuelve <c>false</c>.</param>
    /// <returns><c>true</c> si la clave existe.</returns>
    /// <exception cref="ArgumentNullException">Si la clave es <c>null</c>.</exception>
    public bool IntentarObtener(TClave clave, [MaybeNullWhen(false)] out TValor valor)
    {
        NodoAvl<TClave, TValor>? nodo = BuscarNodo(clave);
        if (nodo is null)
        {
            valor = default;
            return false;
        }

        valor = nodo.Valor;
        return true;
    }

    /// <summary>Indica si la clave existe (busqueda iterativa).</summary>
    /// <remarks>Tiempo O(log n) garantizado, espacio O(1).</remarks>
    /// <param name="clave">Clave no nula.</param>
    /// <returns><c>true</c> si la clave existe.</returns>
    /// <exception cref="ArgumentNullException">Si la clave es <c>null</c>.</exception>
    public bool Contiene(TClave clave) => BuscarNodo(clave) is not null;

    /// <summary>
    /// Elimina el par (recursivo). Casos: (1) hoja: se quita; (2) un hijo: el hijo ocupa su lugar;
    /// (3) dos hijos: se copia el SUCESOR INORDEN (minimo del subarbol derecho) y se elimina el sucesor.
    /// Luego se rebalancea el camino de regreso a la raiz.
    /// </summary>
    /// <remarks>Tiempo O(log n) garantizado (puede requerir O(log n) rotaciones); espacio O(log n) de recursion.</remarks>
    /// <param name="clave">Clave no nula.</param>
    /// <returns><c>true</c> si se elimino; <c>false</c> si la clave no existia.</returns>
    /// <exception cref="ArgumentNullException">Si la clave es <c>null</c>.</exception>
    public bool Eliminar(TClave clave)
    {
        ValidarClave(clave);
        bool eliminado = false;
        _raiz = EliminarRecursivo(_raiz, clave, ref eliminado);
        if (eliminado)
        {
            _contar--;
            _version++;
        }

        return eliminado;
    }

    /// <summary>Devuelve la clave menor (nodo mas a la izquierda).</summary>
    /// <remarks>Tiempo O(log n), espacio O(1).</remarks>
    /// <returns>La clave minima.</returns>
    /// <exception cref="EstructuraVaciaException">Si el arbol esta vacio.</exception>
    public TClave Minimo()
    {
        NodoAvl<TClave, TValor> nodo = _raiz ?? throw new EstructuraVaciaException("El arbol AVL esta vacio: no hay minimo.");
        while (nodo.Izquierdo is not null)
        {
            nodo = nodo.Izquierdo;
        }

        return nodo.Clave;
    }

    /// <summary>Devuelve la clave mayor (nodo mas a la derecha).</summary>
    /// <remarks>Tiempo O(log n), espacio O(1).</remarks>
    /// <returns>La clave maxima.</returns>
    /// <exception cref="EstructuraVaciaException">Si el arbol esta vacio.</exception>
    public TClave Maximo()
    {
        NodoAvl<TClave, TValor> nodo = _raiz ?? throw new EstructuraVaciaException("El arbol AVL esta vacio: no hay maximo.");
        while (nodo.Derecho is not null)
        {
            nodo = nodo.Derecho;
        }

        return nodo.Clave;
    }

    /// <summary>Claves en orden IZQUIERDO - RAIZ - DERECHO (orden ascendente).</summary>
    /// <remarks>Tiempo O(n), espacio O(n) del arreglo + O(log n) de recursion.</remarks>
    /// <returns>Arreglo nuevo con las claves.</returns>
    public TClave[] RecorridoInorden()
    {
        var claves = new TClave[_contar];
        int i = 0;
        Inorden(_raiz, claves, ref i);
        return claves;
    }

    /// <summary>Claves en orden RAIZ - IZQUIERDO - DERECHO (refleja la forma del arbol).</summary>
    /// <remarks>Tiempo O(n), espacio O(n) del arreglo + O(log n) de recursion.</remarks>
    /// <returns>Arreglo nuevo con las claves.</returns>
    public TClave[] RecorridoPreorden()
    {
        var claves = new TClave[_contar];
        int i = 0;
        Preorden(_raiz, claves, ref i);
        return claves;
    }

    /// <summary>Claves en orden IZQUIERDO - DERECHO - RAIZ.</summary>
    /// <remarks>Tiempo O(n), espacio O(n) del arreglo + O(log n) de recursion.</remarks>
    /// <returns>Arreglo nuevo con las claves.</returns>
    public TClave[] RecorridoPostorden()
    {
        var claves = new TClave[_contar];
        int i = 0;
        Postorden(_raiz, claves, ref i);
        return claves;
    }

    /// <summary>
    /// Devuelve, en orden ascendente, las claves k con <paramref name="desde"/> &lt;= k &lt;= <paramref name="hasta"/>.
    /// Solo desciende por los subarboles que pueden contener claves del rango (poda).
    /// </summary>
    /// <remarks>Tiempo O(log n + k), con k = claves devueltas; espacio O(k) + O(log n) de recursion.</remarks>
    /// <param name="desde">Limite inferior inclusivo.</param>
    /// <param name="hasta">Limite superior inclusivo.</param>
    /// <returns>Arreglo nuevo con las claves del rango (vacio si no hay).</returns>
    /// <exception cref="ArgumentNullException">Si algun limite es <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Si <paramref name="desde"/> es mayor que <paramref name="hasta"/>.</exception>
    public TClave[] BuscarRango(TClave desde, TClave hasta)
    {
        ValidarClave(desde, nameof(desde));
        ValidarClave(hasta, nameof(hasta));
        if (_comparador.Compare(desde, hasta) > 0)
        {
            throw new ArgumentOutOfRangeException(nameof(desde), desde, "El limite 'desde' no puede ser mayor que 'hasta'.");
        }

        var resultado = new ArregloDinamico<TClave>();
        Rango(_raiz, desde, hasta, resultado);
        return resultado.ACopiaArreglo();
    }

    /// <summary>Claves en orden ascendente (igual a <see cref="RecorridoInorden"/>).</summary>
    /// <remarks>Tiempo O(n), espacio O(n).</remarks>
    /// <returns>Arreglo nuevo con las claves.</returns>
    public TClave[] Claves() => RecorridoInorden();

    /// <summary>Valores en el orden ascendente de sus claves.</summary>
    /// <remarks>Tiempo O(n), espacio O(n) + O(log n) de recursion.</remarks>
    /// <returns>Arreglo nuevo con los valores.</returns>
    public TValor[] Valores()
    {
        var valores = new TValor[_contar];
        int i = 0;
        InordenValores(_raiz, valores, ref i);
        return valores;
    }

    /// <summary>Elimina todos los pares soltando la raiz (el GC libera los nodos inalcanzables).</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public void Limpiar()
    {
        _raiz = null;
        _contar = 0;
        _version++;
    }

    /// <summary>
    /// Verifica las invariantes del AVL: (1) orden de ABB estricto (izquierdo &lt; nodo &lt; derecho en TODO el
    /// subarbol, no solo con los hijos directos); (2) la altura guardada en cada nodo es correcta;
    /// (3) el factor de balance de cada nodo esta en {-1, 0, 1}; (4) <see cref="Contar"/> coincide con los nodos.
    /// Pensado para pruebas y diagnostico.
    /// </summary>
    /// <remarks>Tiempo O(n), espacio O(log n) de recursion.</remarks>
    /// <exception cref="InvarianteVioladaException">Con la descripcion de la primera invariante rota que encuentre.</exception>
    public void ValidarInvariantes()
    {
        int nodos = 0;
        Validar(_raiz, null, null, ref nodos);
        if (nodos != _contar)
        {
            throw new InvarianteVioladaException($"Contar = {_contar} pero el arbol tiene {nodos} nodos.");
        }
    }

    /// <summary>Recorre los pares en orden ascendente de clave (inorden iterativo con <see cref="Pila{T}"/> propia).</summary>
    /// <remarks>
    /// Tiempo O(n) para el recorrido completo (O(1) amortizado por elemento), espacio O(log n) de la pila.
    /// Lanza <see cref="InvalidOperationException"/> si el arbol se modifica durante el recorrido.
    /// </remarks>
    /// <returns>Enumerador de pares ordenados.</returns>
    public IEnumerator<ParClaveValor<TClave, TValor>> GetEnumerator()
    {
        int versionInicial = _version;
        var pila = new Pila<NodoAvl<TClave, TValor>>();
        NodoAvl<TClave, TValor>? actual = _raiz;
        while (actual is not null || !pila.EstaVacia)
        {
            while (actual is not null)
            {
                pila.Apilar(actual);
                actual = actual.Izquierdo;
            }

            NodoAvl<TClave, TValor> nodo = pila.Desapilar();
            yield return new ParClaveValor<TClave, TValor>(nodo.Clave, nodo.Valor);
            if (versionInicial != _version)
            {
                throw new InvalidOperationException("El arbol AVL se modifico durante el recorrido.");
            }

            actual = nodo.Derecho;
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    // ---------------- Insercion / eliminacion recursivas ----------------

    private NodoAvl<TClave, TValor> Insertar(NodoAvl<TClave, TValor>? nodo, TClave clave, TValor valor, bool reemplazar)
    {
        if (nodo is null)
        {
            _contar++;
            return new NodoAvl<TClave, TValor>(clave, valor);
        }

        int comparacion = _comparador.Compare(clave, nodo.Clave);
        if (comparacion < 0)
        {
            nodo.Izquierdo = Insertar(nodo.Izquierdo, clave, valor, reemplazar);
        }
        else if (comparacion > 0)
        {
            nodo.Derecho = Insertar(nodo.Derecho, clave, valor, reemplazar);
        }
        else
        {
            // La excepcion se lanza antes de modificar cualquier enlace: el arbol queda intacto.
            if (!reemplazar)
            {
                throw new ClaveDuplicadaException($"La clave '{clave}' ya existe en el arbol AVL.");
            }

            nodo.Valor = valor;
            return nodo;
        }

        return Balancear(nodo);
    }

    private NodoAvl<TClave, TValor>? EliminarRecursivo(NodoAvl<TClave, TValor>? nodo, TClave clave, ref bool eliminado)
    {
        if (nodo is null)
        {
            return null; // la clave no existe
        }

        int comparacion = _comparador.Compare(clave, nodo.Clave);
        if (comparacion < 0)
        {
            nodo.Izquierdo = EliminarRecursivo(nodo.Izquierdo, clave, ref eliminado);
        }
        else if (comparacion > 0)
        {
            nodo.Derecho = EliminarRecursivo(nodo.Derecho, clave, ref eliminado);
        }
        else
        {
            eliminado = true;
            if (nodo.Izquierdo is null && nodo.Derecho is null)
            {
                // Caso 1: hoja.
                Desenlazar(nodo);
                return null;
            }

            if (nodo.Izquierdo is null || nodo.Derecho is null)
            {
                // Caso 2: un solo hijo; el hijo (ya balanceado) ocupa el lugar del nodo.
                NodoAvl<TClave, TValor> hijo = nodo.Izquierdo ?? nodo.Derecho!;
                Desenlazar(nodo);
                return hijo;
            }

            // Caso 3: dos hijos. Se copia el sucesor inorden y se elimina del subarbol derecho.
            NodoAvl<TClave, TValor> sucesor = nodo.Derecho;
            while (sucesor.Izquierdo is not null)
            {
                sucesor = sucesor.Izquierdo;
            }

            nodo.Clave = sucesor.Clave;
            nodo.Valor = sucesor.Valor;
            nodo.Derecho = EliminarMinimo(nodo.Derecho);
        }

        return Balancear(nodo);
    }

    /// <summary>Quita el nodo minimo del subarbol (el sucesor inorden), rebalanceando al regresar.</summary>
    private NodoAvl<TClave, TValor>? EliminarMinimo(NodoAvl<TClave, TValor> nodo)
    {
        if (nodo.Izquierdo is null)
        {
            NodoAvl<TClave, TValor>? derecho = nodo.Derecho;
            Desenlazar(nodo);
            return derecho;
        }

        nodo.Izquierdo = EliminarMinimo(nodo.Izquierdo);
        return Balancear(nodo);
    }

    // ---------------- Balanceo y rotaciones ----------------

    /// <summary>Actualiza la altura y, si el factor de balance sale de {-1, 0, 1}, aplica la rotacion que corresponde.</summary>
    private static NodoAvl<TClave, TValor> Balancear(NodoAvl<TClave, TValor> nodo)
    {
        ActualizarAltura(nodo);
        int balance = FactorBalance(nodo);
        if (balance > 1)
        {
            // Cargado a la izquierda.
            if (FactorBalance(nodo.Izquierdo!) < 0)
            {
                // Caso ID (izquierda-derecha): rotacion doble.
                nodo.Izquierdo = RotarIzquierda(nodo.Izquierdo!);
            }

            // Caso II (izquierda-izquierda): rotacion simple a la derecha.
            return RotarDerecha(nodo);
        }

        if (balance < -1)
        {
            // Cargado a la derecha.
            if (FactorBalance(nodo.Derecho!) > 0)
            {
                // Caso DI (derecha-izquierda): rotacion doble.
                nodo.Derecho = RotarDerecha(nodo.Derecho!);
            }

            // Caso DD (derecha-derecha): rotacion simple a la izquierda.
            return RotarIzquierda(nodo);
        }

        return nodo;
    }

    /// <summary>
    /// Rotacion simple a la derecha sobre <paramref name="y"/>:
    /// <code>
    ///       y            x
    ///      / \          / \
    ///     x   C   =>   A   y
    ///    / \              / \
    ///   A   B            B   C
    /// </code>
    /// O(1).
    /// </summary>
    private static NodoAvl<TClave, TValor> RotarDerecha(NodoAvl<TClave, TValor> y)
    {
        NodoAvl<TClave, TValor> x = y.Izquierdo!;
        y.Izquierdo = x.Derecho;
        x.Derecho = y;
        ActualizarAltura(y);
        ActualizarAltura(x);
        return x;
    }

    /// <summary>Rotacion simple a la izquierda (espejo de <see cref="RotarDerecha"/>). O(1).</summary>
    private static NodoAvl<TClave, TValor> RotarIzquierda(NodoAvl<TClave, TValor> x)
    {
        NodoAvl<TClave, TValor> y = x.Derecho!;
        x.Derecho = y.Izquierdo;
        y.Izquierdo = x;
        ActualizarAltura(x);
        ActualizarAltura(y);
        return y;
    }

    private static int AlturaDe(NodoAvl<TClave, TValor>? nodo) => nodo?.Altura ?? 0;

    private static int FactorBalance(NodoAvl<TClave, TValor> nodo) => AlturaDe(nodo.Izquierdo) - AlturaDe(nodo.Derecho);

    private static void ActualizarAltura(NodoAvl<TClave, TValor> nodo)
    {
        int izquierda = AlturaDe(nodo.Izquierdo);
        int derecha = AlturaDe(nodo.Derecho);
        nodo.Altura = 1 + (izquierda > derecha ? izquierda : derecha);
    }

    // ---------------- Busqueda iterativa y recorridos ----------------

    private NodoAvl<TClave, TValor>? BuscarNodo(TClave clave)
    {
        ValidarClave(clave);
        NodoAvl<TClave, TValor>? actual = _raiz;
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

    private static void Inorden(NodoAvl<TClave, TValor>? nodo, TClave[] destino, ref int i)
    {
        if (nodo is null)
        {
            return;
        }

        Inorden(nodo.Izquierdo, destino, ref i);
        destino[i++] = nodo.Clave;
        Inorden(nodo.Derecho, destino, ref i);
    }

    private static void InordenValores(NodoAvl<TClave, TValor>? nodo, TValor[] destino, ref int i)
    {
        if (nodo is null)
        {
            return;
        }

        InordenValores(nodo.Izquierdo, destino, ref i);
        destino[i++] = nodo.Valor;
        InordenValores(nodo.Derecho, destino, ref i);
    }

    private static void Preorden(NodoAvl<TClave, TValor>? nodo, TClave[] destino, ref int i)
    {
        if (nodo is null)
        {
            return;
        }

        destino[i++] = nodo.Clave;
        Preorden(nodo.Izquierdo, destino, ref i);
        Preorden(nodo.Derecho, destino, ref i);
    }

    private static void Postorden(NodoAvl<TClave, TValor>? nodo, TClave[] destino, ref int i)
    {
        if (nodo is null)
        {
            return;
        }

        Postorden(nodo.Izquierdo, destino, ref i);
        Postorden(nodo.Derecho, destino, ref i);
        destino[i++] = nodo.Clave;
    }

    private void Rango(NodoAvl<TClave, TValor>? nodo, TClave desde, TClave hasta, ArregloDinamico<TClave> resultado)
    {
        if (nodo is null)
        {
            return;
        }

        int contraDesde = _comparador.Compare(nodo.Clave, desde);
        int contraHasta = _comparador.Compare(nodo.Clave, hasta);
        if (contraDesde > 0)
        {
            Rango(nodo.Izquierdo, desde, hasta, resultado); // puede haber claves del rango a la izquierda
        }

        if (contraDesde >= 0 && contraHasta <= 0)
        {
            resultado.Agregar(nodo.Clave);
        }

        if (contraHasta < 0)
        {
            Rango(nodo.Derecho, desde, hasta, resultado); // puede haber claves del rango a la derecha
        }
    }

    private int Validar(NodoAvl<TClave, TValor>? nodo, NodoAvl<TClave, TValor>? cotaInferior, NodoAvl<TClave, TValor>? cotaSuperior, ref int nodos)
    {
        if (nodo is null)
        {
            return 0;
        }

        nodos++;
        if (cotaInferior is not null && _comparador.Compare(nodo.Clave, cotaInferior.Clave) <= 0)
        {
            throw new InvarianteVioladaException($"Orden ABB roto: '{nodo.Clave}' no es mayor que su ancestro '{cotaInferior.Clave}'.");
        }

        if (cotaSuperior is not null && _comparador.Compare(nodo.Clave, cotaSuperior.Clave) >= 0)
        {
            throw new InvarianteVioladaException($"Orden ABB roto: '{nodo.Clave}' no es menor que su ancestro '{cotaSuperior.Clave}'.");
        }

        int izquierda = Validar(nodo.Izquierdo, cotaInferior, nodo, ref nodos);
        int derecha = Validar(nodo.Derecho, nodo, cotaSuperior, ref nodos);
        int alturaReal = 1 + (izquierda > derecha ? izquierda : derecha);
        if (nodo.Altura != alturaReal)
        {
            throw new InvarianteVioladaException($"Altura incorrecta en '{nodo.Clave}': guardada {nodo.Altura}, real {alturaReal}.");
        }

        int balance = izquierda - derecha;
        if (balance < -1 || balance > 1)
        {
            throw new InvarianteVioladaException($"Factor de balance {balance} fuera de {{-1, 0, 1}} en '{nodo.Clave}'.");
        }

        return alturaReal;
    }

    private static void Desenlazar(NodoAvl<TClave, TValor> nodo)
    {
        nodo.Izquierdo = null;
        nodo.Derecho = null;
        nodo.Clave = default!;
        nodo.Valor = default!;
    }

    private static IComparer<TClave> ComparadorPorDefecto() =>
        typeof(TClave) == typeof(string) ? (IComparer<TClave>)(object)StringComparer.Ordinal : Comparer<TClave>.Default;

    private static void ValidarClave(TClave clave, string nombre = "clave")
    {
        if (clave is null)
        {
            throw new ArgumentNullException(nombre);
        }
    }
}
