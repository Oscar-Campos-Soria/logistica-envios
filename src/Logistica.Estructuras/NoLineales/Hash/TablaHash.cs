using System.Collections;
using System.Diagnostics.CodeAnalysis;
using Logistica.Estructuras.Contratos;
using Logistica.Estructuras.Excepciones;

namespace Logistica.Estructuras.NoLineales.Hash;

/// <summary>
/// Tabla hash generica con ENCADENAMIENTO SEPARADO: un arreglo propio de m cubetas donde cada cubeta
/// es una lista enlazada simple de <see cref="NodoHash{TClave, TValor}"/>. Las claves que colisionan
/// (misma cubeta) se encadenan en la misma lista.
/// </summary>
/// <remarks>
/// <para>
/// m siempre es potencia de 2, asi que la cubeta se calcula con una mascara en lugar de un modulo:
/// <c>indice = dispersion &amp; (m - 1)</c>. Por eso la funcion de dispersion debe repartir bien los bits
/// bajos (ver <see cref="DispersionFnv1a"/> y <see cref="DispersionGenerica{T}"/>).
/// </para>
/// <para>
/// Factor de carga a = n / m. Cuando una insercion haria que a supere <see cref="FactorCargaMaximo"/> (0.75)
/// se hace REHASH: se reserva un arreglo de 2m cubetas y se reubican todos los nodos (O(n + m)). Como m
/// se duplica, el costo total de n inserciones es O(n): O(1) amortizado por insercion.
/// </para>
/// <para>
/// Complejidad: busqueda, insercion y eliminacion O(1) PROMEDIO (cadenas de longitud esperada a &lt;= 0.75
/// suponiendo dispersion uniforme); O(n) PEOR CASO si todas las claves colisionan en la misma cubeta.
/// Espacio O(n + m).
/// </para>
/// <para>
/// Al eliminar, el nodo se desenlaza y se anulan su <c>Siguiente</c>, su clave y su valor, para que la
/// tabla no retenga referencias (liberacion de memoria con recolector de basura).
/// </para>
/// <para>El recorrido no tiene orden definido y lanza <see cref="InvalidOperationException"/> si la tabla se modifica durante el.</para>
/// </remarks>
/// <typeparam name="TClave">Tipo de la clave (no nula).</typeparam>
/// <typeparam name="TValor">Tipo del valor.</typeparam>
public sealed class TablaHash<TClave, TValor> : IDiccionario<TClave, TValor>
    where TClave : notnull
{
    /// <summary>Numero de cubetas cuando no se indica otro.</summary>
    public const int CubetasPorDefecto = 16;

    /// <summary>Factor de carga a partir del cual se duplica el numero de cubetas.</summary>
    public const double FactorCargaMaximo = 0.75;

    /// <summary>Maximo numero de cubetas (2^30); a partir de ahi ya no se hace rehash y las cadenas crecen.</summary>
    public const int CubetasMaximas = 1 << 30;

    private readonly IFuncionDispersion<TClave> _dispersion;
    private readonly IEqualityComparer<TClave> _comparador;
    private NodoHash<TClave, TValor>?[] _cubetas;
    private int _umbralRehash;
    private int _contar;
    private int _cubetasOcupadas;
    private int _totalRehashes;
    private int _version;

    /// <summary>Crea una tabla vacia.</summary>
    /// <remarks>Tiempo O(m), espacio O(m), con m = numero de cubetas iniciales redondeado a potencia de 2.</remarks>
    /// <param name="cubetasIniciales">Cubetas iniciales (se redondea hacia arriba a potencia de 2); debe ser mayor que 0.</param>
    /// <param name="funcionDispersion">
    /// Funcion de dispersion. Si es <c>null</c>: <see cref="DispersionFnv1a"/> cuando la clave es <c>string</c> y no se
    /// indico un comparador propio; en otro caso <see cref="DispersionGenerica{T}"/> sobre el comparador de igualdad.
    /// </param>
    /// <param name="comparadorIgualdad">Comparador de igualdad de claves; si es <c>null</c>, <see cref="EqualityComparer{T}.Default"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException">Si <paramref name="cubetasIniciales"/> es menor o igual a 0 o mayor que <see cref="CubetasMaximas"/>.</exception>
    public TablaHash(
        int cubetasIniciales = CubetasPorDefecto,
        IFuncionDispersion<TClave>? funcionDispersion = null,
        IEqualityComparer<TClave>? comparadorIgualdad = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(cubetasIniciales);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(cubetasIniciales, CubetasMaximas);

        _comparador = comparadorIgualdad ?? EqualityComparer<TClave>.Default;
        _dispersion = funcionDispersion ?? DispersionPorDefecto.Crear(comparadorIgualdad);
        _cubetas = new NodoHash<TClave, TValor>?[CubetasHash.SiguientePotenciaDeDos(cubetasIniciales)];
        _umbralRehash = CubetasHash.Umbral(_cubetas.Length);
    }

    /// <summary>Numero de pares almacenados.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public int Contar => _contar;

    /// <summary>Indica si la tabla no contiene pares.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public bool EstaVacia => _contar == 0;

    // ---------------- Metricas para el reporte ----------------

    /// <summary>Numero de cubetas (m), siempre potencia de 2.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public int CantidadCubetas => _cubetas.Length;

    /// <summary>Factor de carga actual a = n / m.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public double FactorCarga => (double)_contar / _cubetas.Length;

    /// <summary>Numero de cubetas con al menos un nodo.</summary>
    /// <remarks>Tiempo O(1) (se mantiene incrementalmente), espacio O(1).</remarks>
    public int CubetasOcupadas => _cubetasOcupadas;

    /// <summary>Longitud de la cadena mas larga (peor busqueda actual). 0 si la tabla esta vacia.</summary>
    /// <remarks>Tiempo O(n + m) (se calcula al consultarla), espacio O(1).</remarks>
    public int LongitudMaximaCadena
    {
        get
        {
            int maxima = 0;
            for (int i = 0; i < _cubetas.Length; i++)
            {
                int longitud = 0;
                for (NodoHash<TClave, TValor>? n = _cubetas[i]; n is not null; n = n.Siguiente)
                {
                    longitud++;
                }

                if (longitud > maxima)
                {
                    maxima = longitud;
                }
            }

            return maxima;
        }
    }

    /// <summary>Numero de rehash realizados desde la creacion de la tabla.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public int TotalRehashes => _totalRehashes;

    /// <summary>
    /// Lectura: devuelve el valor asociado. Escritura: inserta el par o reemplaza el valor si la clave ya existe.
    /// </summary>
    /// <remarks>Tiempo O(1) promedio (escritura O(1) amortizado por el rehash), O(n) peor caso; espacio O(1) amortizado.</remarks>
    /// <param name="clave">Clave no nula.</param>
    /// <exception cref="ClaveNoEncontradaException">Al leer una clave inexistente.</exception>
    /// <exception cref="ArgumentNullException">Si la clave es <c>null</c>.</exception>
    public TValor this[TClave clave]
    {
        get => Obtener(clave);
        set => Insertar(clave, value, reemplazar: true);
    }

    /// <summary>Agrega un par nuevo al inicio de la cadena de su cubeta.</summary>
    /// <remarks>
    /// Tiempo O(1) promedio / amortizado (recorre la cadena para detectar duplicados; O(n + m) cuando hay rehash),
    /// O(n) peor caso. Espacio O(1) amortizado (un nodo).
    /// </remarks>
    /// <param name="clave">Clave unica no nula.</param>
    /// <param name="valor">Valor asociado.</param>
    /// <exception cref="ClaveDuplicadaException">Si la clave ya existe.</exception>
    /// <exception cref="ArgumentNullException">Si la clave es <c>null</c>.</exception>
    public void Agregar(TClave clave, TValor valor) => Insertar(clave, valor, reemplazar: false);

    /// <summary>Devuelve el valor asociado a la clave.</summary>
    /// <remarks>Tiempo O(1) promedio, O(n) peor caso; espacio O(1).</remarks>
    /// <param name="clave">Clave no nula.</param>
    /// <returns>El valor asociado.</returns>
    /// <exception cref="ClaveNoEncontradaException">Si la clave no existe.</exception>
    /// <exception cref="ArgumentNullException">Si la clave es <c>null</c>.</exception>
    public TValor Obtener(TClave clave)
    {
        NodoHash<TClave, TValor> nodo = BuscarNodo(clave, out _)
            ?? throw new ClaveNoEncontradaException($"La clave '{clave}' no existe en la tabla hash.");
        return nodo.Valor;
    }

    /// <summary>Intenta obtener el valor asociado sin lanzar excepcion.</summary>
    /// <remarks>Tiempo O(1) promedio, O(n) peor caso; espacio O(1).</remarks>
    /// <param name="clave">Clave no nula.</param>
    /// <param name="valor">Valor encontrado; indefinido si devuelve <c>false</c>.</param>
    /// <returns><c>true</c> si la clave existe.</returns>
    /// <exception cref="ArgumentNullException">Si la clave es <c>null</c>.</exception>
    public bool IntentarObtener(TClave clave, [MaybeNullWhen(false)] out TValor valor)
    {
        NodoHash<TClave, TValor>? nodo = BuscarNodo(clave, out _);
        if (nodo is null)
        {
            valor = default;
            return false;
        }

        valor = nodo.Valor;
        return true;
    }

    /// <summary>Indica si la clave existe.</summary>
    /// <remarks>Tiempo O(1) promedio, O(n) peor caso; espacio O(1).</remarks>
    /// <param name="clave">Clave no nula.</param>
    /// <returns><c>true</c> si la clave existe.</returns>
    /// <exception cref="ArgumentNullException">Si la clave es <c>null</c>.</exception>
    public bool Contiene(TClave clave) => BuscarNodo(clave, out _) is not null;

    /// <summary>Elimina el par: desenlaza el nodo de su cadena y anula su siguiente, su clave y su valor.</summary>
    /// <remarks>Tiempo O(1) promedio, O(n) peor caso; espacio O(1).</remarks>
    /// <param name="clave">Clave no nula.</param>
    /// <returns><c>true</c> si se elimino; <c>false</c> si la clave no existia.</returns>
    /// <exception cref="ArgumentNullException">Si la clave es <c>null</c>.</exception>
    public bool Eliminar(TClave clave)
    {
        uint dispersion = Dispersar(clave);
        int indice = CubetasHash.IndiceDe(dispersion, _cubetas.Length);
        NodoHash<TClave, TValor>? anterior = null;
        for (NodoHash<TClave, TValor>? actual = _cubetas[indice]; actual is not null; actual = actual.Siguiente)
        {
            if (actual.Dispersion == dispersion && _comparador.Equals(actual.Clave, clave))
            {
                if (anterior is null)
                {
                    _cubetas[indice] = actual.Siguiente;
                    if (actual.Siguiente is null)
                    {
                        _cubetasOcupadas--;
                    }
                }
                else
                {
                    anterior.Siguiente = actual.Siguiente;
                }

                actual.Siguiente = null;
                actual.Clave = default!;
                actual.Valor = default!;
                _contar--;
                _version++;
                return true;
            }

            anterior = actual;
        }

        return false;
    }

    /// <summary>Devuelve las claves en un arreglo nuevo (orden: por cubeta, sin significado).</summary>
    /// <remarks>Tiempo O(n + m), espacio O(n).</remarks>
    /// <returns>Arreglo con las n claves.</returns>
    public TClave[] Claves()
    {
        var claves = new TClave[_contar];
        int i = 0;
        for (int c = 0; c < _cubetas.Length; c++)
        {
            for (NodoHash<TClave, TValor>? n = _cubetas[c]; n is not null; n = n.Siguiente)
            {
                claves[i++] = n.Clave;
            }
        }

        return claves;
    }

    /// <summary>Devuelve los valores en un arreglo nuevo, en el mismo orden que <see cref="Claves"/>.</summary>
    /// <remarks>Tiempo O(n + m), espacio O(n).</remarks>
    /// <returns>Arreglo con los n valores.</returns>
    public TValor[] Valores()
    {
        var valores = new TValor[_contar];
        int i = 0;
        for (int c = 0; c < _cubetas.Length; c++)
        {
            for (NodoHash<TClave, TValor>? n = _cubetas[c]; n is not null; n = n.Siguiente)
            {
                valores[i++] = n.Valor;
            }
        }

        return valores;
    }

    /// <summary>
    /// Elimina todos los pares anulando cada cubeta (las cadenas quedan inalcanzables y el GC las libera).
    /// Conserva el numero de cubetas y el contador de rehash.
    /// </summary>
    /// <remarks>Tiempo O(m), espacio O(1).</remarks>
    public void Limpiar()
    {
        for (int i = 0; i < _cubetas.Length; i++)
        {
            _cubetas[i] = null;
        }

        _contar = 0;
        _cubetasOcupadas = 0;
        _version++;
    }

    /// <summary>Recorre los pares cubeta por cubeta (sin orden significativo).</summary>
    /// <remarks>
    /// Tiempo O(n + m) para el recorrido completo, espacio O(1).
    /// Lanza <see cref="InvalidOperationException"/> si la tabla se modifica durante el recorrido.
    /// </remarks>
    /// <returns>Enumerador de pares.</returns>
    public IEnumerator<ParClaveValor<TClave, TValor>> GetEnumerator()
    {
        int versionInicial = _version;
        for (int c = 0; c < _cubetas.Length; c++)
        {
            NodoHash<TClave, TValor>? actual = _cubetas[c];
            while (actual is not null)
            {
                var par = new ParClaveValor<TClave, TValor>(actual.Clave, actual.Valor);
                actual = actual.Siguiente;
                yield return par;
                VerificarVersion(versionInicial);
            }
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private void Insertar(TClave clave, TValor valor, bool reemplazar)
    {
        uint dispersion = Dispersar(clave);
        NodoHash<TClave, TValor>? existente = BuscarNodo(clave, dispersion);
        if (existente is not null)
        {
            if (!reemplazar)
            {
                throw new ClaveDuplicadaException($"La clave '{clave}' ya existe en la tabla hash.");
            }

            existente.Valor = valor;
            _version++;
            return;
        }

        if (_contar + 1 > _umbralRehash && _cubetas.Length < CubetasMaximas)
        {
            Rehash(_cubetas.Length * 2);
        }

        int indice = CubetasHash.IndiceDe(dispersion, _cubetas.Length);
        NodoHash<TClave, TValor>? cabeza = _cubetas[indice];
        if (cabeza is null)
        {
            _cubetasOcupadas++;
        }

        _cubetas[indice] = new NodoHash<TClave, TValor>(clave, valor, dispersion, cabeza);
        _contar++;
        _version++;
    }

    /// <summary>Reubica todos los nodos en un arreglo de <paramref name="nuevasCubetas"/> cubetas. O(n + m).</summary>
    private void Rehash(int nuevasCubetas)
    {
        var nuevo = new NodoHash<TClave, TValor>?[nuevasCubetas];
        int ocupadas = 0;
        for (int c = 0; c < _cubetas.Length; c++)
        {
            NodoHash<TClave, TValor>? actual = _cubetas[c];
            while (actual is not null)
            {
                NodoHash<TClave, TValor>? siguiente = actual.Siguiente;
                int indice = CubetasHash.IndiceDe(actual.Dispersion, nuevasCubetas);
                if (nuevo[indice] is null)
                {
                    ocupadas++;
                }

                actual.Siguiente = nuevo[indice];
                nuevo[indice] = actual;
                actual = siguiente;
            }
        }

        _cubetas = nuevo;
        _cubetasOcupadas = ocupadas;
        _umbralRehash = CubetasHash.Umbral(nuevasCubetas);
        _totalRehashes++;
    }

    private NodoHash<TClave, TValor>? BuscarNodo(TClave clave, out uint dispersion)
    {
        dispersion = Dispersar(clave);
        return BuscarNodo(clave, dispersion);
    }

    private NodoHash<TClave, TValor>? BuscarNodo(TClave clave, uint dispersion)
    {
        for (NodoHash<TClave, TValor>? n = _cubetas[CubetasHash.IndiceDe(dispersion, _cubetas.Length)]; n is not null; n = n.Siguiente)
        {
            if (n.Dispersion == dispersion && _comparador.Equals(n.Clave, clave))
            {
                return n;
            }
        }

        return null;
    }

    private uint Dispersar(TClave clave)
    {
        if (clave is null)
        {
            throw new ArgumentNullException(nameof(clave));
        }

        return _dispersion.Dispersar(clave);
    }

    /// <summary>
    /// Cada cubeta con su indice y su cadena (<c>GUIA-000003 -&gt; GUIA-000011 -&gt; (vacio)</c>, la mas reciente primero),
    /// con un resumen de n, m, factor de carga, cadena maxima y rehashes. Pensado para tablas pequenas.
    /// </summary>
    /// <remarks>Tiempo O(n + m), espacio O(n + min(m, maxCubetas)) del texto.</remarks>
    /// <param name="maxCubetas">Cubetas que se muestran como maximo; las demas se resumen en una linea.</param>
    /// <returns>El texto.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Si <paramref name="maxCubetas"/> no es positivo.</exception>
    public string VisualizarCubetas(int maxCubetas = 32) => VisualizacionCubetas.Formatear(this, maxCubetas);

    /// <summary>Dispersion que usa la tabla para <paramref name="clave"/> (para la traza). O(longitud de la clave).</summary>
    internal uint DispersionDe(TClave clave) => Dispersar(clave);

    /// <summary>Primer nodo de la cadena de la cubeta <paramref name="indice"/>; <c>null</c> si esta vacia. O(1).</summary>
    internal NodoHash<TClave, TValor>? PrimeroDeCubeta(int indice) => _cubetas[indice];

    private void VerificarVersion(int versionInicial)
    {
        if (versionInicial != _version)
        {
            throw new InvalidOperationException("La tabla hash se modifico durante el recorrido.");
        }
    }
}
