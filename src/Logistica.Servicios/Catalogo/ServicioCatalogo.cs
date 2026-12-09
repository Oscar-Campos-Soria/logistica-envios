using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using Logistica.Dominio.Entidades;
using Logistica.Estructuras.Excepciones;
using Logistica.Estructuras.Lineales;
using Logistica.Estructuras.NoLineales.Arboles;
using Logistica.Estructuras.NoLineales.Hash;

namespace Logistica.Servicios.Catalogo;

/// <summary>
/// Catalogo de paquetes indexado por numero de guia en TRES estructuras que se mantienen sincronizadas:
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item><see cref="TablaHash{TClave, TValor}"/>: busqueda EXACTA por guia en O(1) promedio (la consulta mas frecuente).</item>
/// <item><see cref="ArbolAvl{TClave, TValor}"/>: listado ORDENADO y busqueda por RANGO en O(log n + k), que la tabla
/// hash no puede responder sin recorrer todo.</item>
/// <item><see cref="ArregloDinamico{T}"/> en orden de registro: solo para la busqueda SECUENCIAL O(n) de comparacion
/// (benchmark).</item>
/// </list>
/// <para><b>Atomicidad.</b> <see cref="Registrar"/> inserta en orden hash -&gt; AVL -&gt; arreglo; si una insercion falla,
/// deshace las anteriores antes de propagar la excepcion. <see cref="Eliminar"/> valida primero y luego quita de los tres.
/// Invariante: los tres indices contienen siempre exactamente los mismos paquetes.</para>
/// <para>Espacio O(n) por indice (3n referencias al mismo paquete, no copias).</para>
/// </remarks>
public sealed class ServicioCatalogo
{
    private readonly TablaHash<string, Paquete> _porGuia = new();
    private readonly ArbolAvl<string, Paquete> _ordenado;
    private readonly ArregloDinamico<Paquete> _registro = new();

    /// <summary>Crea un catalogo vacio.</summary>
    public ServicioCatalogo()
        : this(StringComparer.Ordinal)
    {
    }

    /// <summary>Solo para pruebas: permite inyectar el comparador del indice ordenado (p. ej. uno que falla a proposito).</summary>
    internal ServicioCatalogo(IComparer<string> comparadorIndiceOrdenado)
    {
        _ordenado = new ArbolAvl<string, Paquete>(comparadorIndiceOrdenado);
    }

    /// <summary>Numero de paquetes registrados.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public int Contar => _porGuia.Contar;

    /// <summary>Registra un paquete en los tres indices, de forma atomica.</summary>
    /// <remarks>Tiempo O(log n) (domina el AVL; hash O(1) promedio, arreglo O(1) amortizado); espacio O(1) amortizado.</remarks>
    /// <param name="paquete">Paquete a registrar.</param>
    /// <exception cref="ArgumentNullException">Si el paquete es <c>null</c>.</exception>
    /// <exception cref="ClaveDuplicadaException">Si la guia ya esta registrada (no se modifica ningun indice).</exception>
    public void Registrar(Paquete paquete)
    {
        ArgumentNullException.ThrowIfNull(paquete);
        string guia = paquete.NumeroGuia;
        _porGuia.Agregar(guia, paquete); // lanza ClaveDuplicadaException si ya existe
        try
        {
            _ordenado.Agregar(guia, paquete);
        }
        catch
        {
            _porGuia.Eliminar(guia);
            throw;
        }

        try
        {
            _registro.Agregar(paquete);
        }
        catch
        {
            _ordenado.Eliminar(guia);
            _porGuia.Eliminar(guia);
            throw;
        }
    }

    /// <summary>Busqueda exacta por guia en la tabla hash.</summary>
    /// <remarks>Tiempo O(1) promedio (O(L) para dispersar la guia de longitud L), espacio O(1).</remarks>
    /// <param name="guia">Numero de guia.</param>
    /// <returns>El paquete.</returns>
    /// <exception cref="ClaveNoEncontradaException">Si la guia no esta registrada.</exception>
    /// <exception cref="ArgumentNullException">Si la guia es <c>null</c>.</exception>
    public Paquete ObtenerPorGuia(string guia) =>
        IntentarObtenerPorGuia(guia, out Paquete? paquete)
            ? paquete
            : throw new ClaveNoEncontradaException($"La guia '{guia}' no esta registrada en el catalogo.");

    /// <summary>Busqueda exacta por guia sin lanzar excepcion si no existe.</summary>
    /// <remarks>Tiempo O(1) promedio, espacio O(1).</remarks>
    /// <param name="guia">Numero de guia.</param>
    /// <param name="paquete">Paquete encontrado; indefinido si devuelve <c>false</c>.</param>
    /// <returns><c>true</c> si la guia esta registrada.</returns>
    /// <exception cref="ArgumentNullException">Si la guia es <c>null</c>.</exception>
    public bool IntentarObtenerPorGuia(string guia, [MaybeNullWhen(false)] out Paquete paquete) => _porGuia.IntentarObtener(guia, out paquete);

    /// <summary>
    /// Busqueda SECUENCIAL por guia en el arreglo de registro. Existe solo para COMPARAR contra la tabla hash en el
    /// benchmark; en el sistema se usa <see cref="ObtenerPorGuia"/>.
    /// </summary>
    /// <remarks>Tiempo O(n), espacio O(1).</remarks>
    /// <param name="guia">Numero de guia.</param>
    /// <returns>El paquete.</returns>
    /// <exception cref="ClaveNoEncontradaException">Si la guia no esta registrada.</exception>
    /// <exception cref="ArgumentNullException">Si la guia es <c>null</c>.</exception>
    public Paquete BuscarSecuencial(string guia)
    {
        ArgumentNullException.ThrowIfNull(guia);
        foreach (Paquete paquete in _registro)
        {
            if (string.Equals(paquete.NumeroGuia, guia, StringComparison.Ordinal))
            {
                return paquete;
            }
        }

        throw new ClaveNoEncontradaException($"La guia '{guia}' no esta registrada en el catalogo.");
    }

    /// <summary>
    /// Busca una guia con la tabla hash y con <see cref="BuscarSecuencial"/>, midiendo ambos tiempos con
    /// <see cref="Stopwatch"/>. Antes de medir hace una llamada de calentamiento de cada busqueda (la primera incluye la
    /// compilacion JIT y sesgaria la comparacion). Es UNA medicion orientativa; las rigurosas estan en el banco de pruebas.
    /// </summary>
    /// <remarks>Tiempo O(n) por la busqueda secuencial; espacio O(1).</remarks>
    /// <param name="guia">Guia a buscar.</param>
    /// <returns>El paquete (o <c>null</c>) y los dos tiempos en microsegundos.</returns>
    /// <exception cref="ArgumentNullException">Si la guia es <c>null</c>.</exception>
    public ComparacionBusqueda CompararBusquedas(string guia)
    {
        ArgumentNullException.ThrowIfNull(guia);
        bool existe = IntentarObtenerPorGuia(guia, out _);
        if (existe)
        {
            BuscarSecuencial(guia);
        }

        long t0 = Stopwatch.GetTimestamp();
        bool encontrada = IntentarObtenerPorGuia(guia, out Paquete? paquete);
        long t1 = Stopwatch.GetTimestamp();
        double hash = Stopwatch.GetElapsedTime(t0, t1).TotalMicroseconds;
        if (!encontrada)
        {
            return new ComparacionBusqueda(guia, null, hash, null);
        }

        long t2 = Stopwatch.GetTimestamp();
        BuscarSecuencial(guia);
        long t3 = Stopwatch.GetTimestamp();
        return new ComparacionBusqueda(guia, paquete, hash, Stopwatch.GetElapsedTime(t2, t3).TotalMicroseconds);
    }

    /// <summary>Elimina el paquete de los tres indices.</summary>
    /// <remarks>Tiempo O(n) (lo domina quitar del arreglo de registro; hash O(1) y AVL O(log n)); espacio O(1).</remarks>
    /// <param name="guia">Numero de guia.</param>
    /// <returns><c>true</c> si estaba registrado y se elimino.</returns>
    /// <exception cref="ArgumentNullException">Si la guia es <c>null</c>.</exception>
    public bool Eliminar(string guia)
    {
        if (!_porGuia.Contiene(guia))
        {
            return false;
        }

        int indice = IndiceEnRegistro(guia);
        _registro.EliminarEn(indice);
        _ordenado.Eliminar(guia);
        _porGuia.Eliminar(guia);
        return true;
    }

    /// <summary>Todos los paquetes ordenados por guia (recorrido inorden del AVL).</summary>
    /// <remarks>Tiempo O(n), espacio O(n).</remarks>
    /// <returns>Arreglo nuevo.</returns>
    public Paquete[] ListarOrdenado() => _ordenado.Valores();

    /// <summary>Paquetes con guia en [desde, hasta] (inclusivo, orden ordinal), ordenados por guia.</summary>
    /// <remarks>Tiempo O(log n + k), con k = paquetes devueltos; espacio O(k).</remarks>
    /// <param name="desde">Guia inicial (no tiene que existir).</param>
    /// <param name="hasta">Guia final (no tiene que existir).</param>
    /// <returns>Arreglo nuevo (vacio si no hay paquetes en el rango).</returns>
    /// <exception cref="ArgumentNullException">Si algun limite es <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Si <paramref name="desde"/> es mayor que <paramref name="hasta"/>.</exception>
    public Paquete[] BuscarRango(string desde, string hasta)
    {
        string[] guias = _ordenado.BuscarRango(desde, hasta);
        var paquetes = new Paquete[guias.Length];
        for (int i = 0; i < guias.Length; i++)
        {
            paquetes[i] = _porGuia.Obtener(guias[i]);
        }

        return paquetes;
    }

    /// <summary>Copia de los paquetes en orden de registro.</summary>
    /// <remarks>Tiempo O(n), espacio O(n).</remarks>
    /// <returns>Arreglo nuevo.</returns>
    public Paquete[] ListarEnOrdenDeRegistro() => _registro.ACopiaArreglo();

    /// <summary>Metricas de los indices para mostrar en la consola y en el reporte.</summary>
    /// <remarks>Tiempo O(n + m) (la cadena maxima recorre las m cubetas), espacio O(1).</remarks>
    /// <returns>Las metricas actuales.</returns>
    public MetricasCatalogo Metricas() => new(
        _porGuia.Contar,
        _porGuia.CantidadCubetas,
        _porGuia.CubetasOcupadas,
        _porGuia.FactorCarga,
        _porGuia.LongitudMaximaCadena,
        _porGuia.TotalRehashes,
        _ordenado.Altura);

    /// <summary>Tamanos de los tres indices (diagnostico de la invariante de sincronizacion para las pruebas).</summary>
    internal (int Hash, int Avl, int Registro) TamanosDeIndices() => (_porGuia.Contar, _ordenado.Contar, _registro.Contar);

    /// <summary>Valida las invariantes del AVL (diagnostico para las pruebas).</summary>
    internal void ValidarIndiceOrdenado() => _ordenado.ValidarInvariantes();

    // Busqueda secuencial por indice: -1 = no encontrado (convencion de Busqueda/).
    private int IndiceEnRegistro(string guia)
    {
        for (int i = 0; i < _registro.Contar; i++)
        {
            if (string.Equals(_registro[i].NumeroGuia, guia, StringComparison.Ordinal))
            {
                return i;
            }
        }

        return -1;
    }
}
