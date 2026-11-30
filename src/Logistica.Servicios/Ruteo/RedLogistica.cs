using System.Globalization;
using System.Text;
using Logistica.Dominio.Entidades;
using Logistica.Estructuras.Contratos;
using Logistica.Estructuras.Excepciones;
using Logistica.Estructuras.NoLineales.Grafos;
using Logistica.Estructuras.NoLineales.Hash;

namespace Logistica.Servicios.Ruteo;

/// <summary>
/// Red de distribucion: un <see cref="GrafoPonderado{T}"/> dirigido cuyos vertices son los CODIGOS de los nodos y
/// cuyos pesos son las distancias en km, mas un indice <see cref="TablaHash{TClave, TValor}"/> codigo -&gt; nodo con
/// los datos completos de cada <see cref="NodoDistribucion"/>.
/// </summary>
/// <remarks>
/// <para><see cref="Version"/> aumenta con cada cambio efectivo (agregar nodo o conexion, eliminar conexion). El
/// <see cref="ServicioRuteo"/> lo usa para saber cuando su cache de caminos minimos quedo obsoleta.</para>
/// <para>Espacio O(V + E).</para>
/// </remarks>
public sealed class RedLogistica
{
    /// <summary>Maximo de nodos que acepta <see cref="FormatearMatrizAdyacencia"/> (la tabla crece como V^2).</summary>
    public const int MaximoNodosEnMatriz = 25;

    private readonly GrafoPonderado<string> _grafo = new();
    private readonly TablaHash<string, NodoDistribucion> _nodos = new();
    private readonly GrafoSoloLectura _vista;

    /// <summary>Crea una red vacia.</summary>
    public RedLogistica()
    {
        _vista = new GrafoSoloLectura(_grafo);
    }

    /// <summary>Crea la red con los nodos y conexiones dados (en ese orden).</summary>
    /// <remarks>Tiempo O(V + E·g) (cada conexion revisa el grado de su origen), espacio O(V + E).</remarks>
    /// <param name="nodos">Nodos de la red.</param>
    /// <param name="conexiones">Conexiones entre nodos existentes.</param>
    /// <exception cref="ArgumentNullException">Si algun arreglo o elemento es <c>null</c>.</exception>
    /// <exception cref="ClaveDuplicadaException">Si hay codigos de nodo repetidos.</exception>
    /// <exception cref="ClaveNoEncontradaException">Si una conexion apunta a un nodo inexistente.</exception>
    public RedLogistica(NodoDistribucion[] nodos, ConexionVial[] conexiones)
        : this()
    {
        ArgumentNullException.ThrowIfNull(nodos);
        ArgumentNullException.ThrowIfNull(conexiones);
        foreach (NodoDistribucion nodo in nodos)
        {
            AgregarNodo(nodo);
        }

        foreach (ConexionVial conexion in conexiones)
        {
            AgregarConexion(conexion);
        }
    }

    /// <summary>Contador de cambios: aumenta en 1 con cada modificacion efectiva de la red.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public int Version { get; private set; }

    /// <summary>Numero de nodos (V).</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public int CantidadNodos => _grafo.CantidadVertices;

    /// <summary>Numero de aristas dirigidas (E); una calle de doble sentido cuenta 2.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public int CantidadAristas => _grafo.CantidadAristas;

    /// <summary>Vista de SOLO LECTURA del grafo (no se puede convertir de regreso al grafo modificable).</summary>
    public IGrafoLectura<string> Grafo => _vista;

    /// <summary>Grafo real, solo para los algoritmos del ensamblado (Dijkstra necesita la clase concreta).</summary>
    internal GrafoPonderado<string> GrafoInterno => _grafo;

    /// <summary>Agrega un nodo aislado.</summary>
    /// <remarks>Tiempo O(1) amortizado, espacio O(1) amortizado.</remarks>
    /// <param name="nodo">Nodo nuevo.</param>
    /// <exception cref="ArgumentNullException">Si el nodo es <c>null</c>.</exception>
    /// <exception cref="ClaveDuplicadaException">Si ya existe un nodo con ese codigo.</exception>
    public void AgregarNodo(NodoDistribucion nodo)
    {
        ArgumentNullException.ThrowIfNull(nodo);
        if (_nodos.Contiene(nodo.Codigo))
        {
            throw new ClaveDuplicadaException($"El nodo '{nodo.Codigo}' ya existe en la red.");
        }

        _grafo.AgregarVertice(nodo.Codigo);
        _nodos.Agregar(nodo.Codigo, nodo);
        Version++;
    }

    /// <summary>Agrega una conexion (una arista, o dos si es de doble sentido). Si ya existia, reemplaza la distancia.</summary>
    /// <remarks>Tiempo O(g) (O(g(a) + g(b)) si es de doble sentido), espacio O(1).</remarks>
    /// <param name="conexion">Conexion entre dos nodos existentes.</param>
    /// <exception cref="ArgumentNullException">Si la conexion es <c>null</c>.</exception>
    /// <exception cref="ClaveNoEncontradaException">Si el origen o el destino no existen (el mensaje nombra el codigo).</exception>
    public void AgregarConexion(ConexionVial conexion)
    {
        ArgumentNullException.ThrowIfNull(conexion);
        ExigirNodo(conexion.CodigoOrigen, "origen");
        ExigirNodo(conexion.CodigoDestino, "destino");
        if (conexion.DobleSentido)
        {
            _grafo.AgregarAristaBidireccional(conexion.CodigoOrigen, conexion.CodigoDestino, conexion.DistanciaKm);
        }
        else
        {
            _grafo.AgregarArista(conexion.CodigoOrigen, conexion.CodigoDestino, conexion.DistanciaKm);
        }

        Version++;
    }

    /// <summary>Elimina la conexion origen -&gt; destino (y destino -&gt; origen si se pide).</summary>
    /// <remarks>Tiempo O(g), espacio O(1). <see cref="Version"/> solo aumenta si se elimino algo.</remarks>
    /// <param name="codigoOrigen">Codigo del origen.</param>
    /// <param name="codigoDestino">Codigo del destino.</param>
    /// <param name="ambosSentidos">Si es <c>true</c>, tambien elimina destino -&gt; origen.</param>
    /// <returns><c>true</c> si se elimino al menos una arista.</returns>
    /// <exception cref="ClaveNoEncontradaException">Si algun nodo no existe.</exception>
    public bool EliminarConexion(string codigoOrigen, string codigoDestino, bool ambosSentidos = false)
    {
        ExigirNodo(codigoOrigen, "origen");
        ExigirNodo(codigoDestino, "destino");
        bool ida = _grafo.EliminarArista(codigoOrigen, codigoDestino);
        bool vuelta = ambosSentidos && _grafo.EliminarArista(codigoDestino, codigoOrigen);
        if (ida || vuelta)
        {
            Version++;
            return true;
        }

        return false;
    }

    /// <summary>Datos del nodo con el codigo dado.</summary>
    /// <remarks>Tiempo O(1) promedio, espacio O(1).</remarks>
    /// <param name="codigo">Codigo del nodo.</param>
    /// <returns>El nodo.</returns>
    /// <exception cref="ClaveNoEncontradaException">Si no existe.</exception>
    public NodoDistribucion ObtenerNodo(string codigo)
    {
        ArgumentNullException.ThrowIfNull(codigo);
        return _nodos.IntentarObtener(codigo, out NodoDistribucion? nodo)
            ? nodo
            : throw new ClaveNoEncontradaException($"El nodo '{codigo}' no existe en la red.");
    }

    /// <summary>Indica si existe un nodo con el codigo dado.</summary>
    /// <remarks>Tiempo O(1) promedio, espacio O(1).</remarks>
    /// <param name="codigo">Codigo del nodo.</param>
    /// <returns><c>true</c> si existe.</returns>
    public bool ContieneNodo(string codigo) => _nodos.Contiene(codigo);

    /// <summary>Todos los nodos en orden de alta.</summary>
    /// <remarks>Tiempo O(V), espacio O(V).</remarks>
    /// <returns>Arreglo nuevo.</returns>
    public NodoDistribucion[] Nodos()
    {
        string[] codigos = _grafo.Vertices();
        var nodos = new NodoDistribucion[codigos.Length];
        for (int i = 0; i < codigos.Length; i++)
        {
            nodos[i] = _nodos.Obtener(codigos[i]);
        }

        return nodos;
    }

    /// <summary>
    /// Tabla de texto con la matriz de adyacencia de los nodos indicados (todos si no se indica ninguno): distancia en km
    /// de fila -&gt; columna, "0" en la diagonal y "-" donde no hay arista directa. Solo para redes pequenas.
    /// </summary>
    /// <remarks>Tiempo O(k^2 · g) con k = nodos elegidos; espacio O(k^2) del texto.</remarks>
    /// <param name="codigos">Codigos de los nodos (filas y columnas, en ese orden); vacio = toda la red.</param>
    /// <returns>La tabla.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Si se piden mas de <see cref="MaximoNodosEnMatriz"/> nodos.</exception>
    /// <exception cref="ClaveNoEncontradaException">Si algun codigo no existe.</exception>
    public string FormatearMatrizAdyacencia(params string[] codigos)
    {
        ArgumentNullException.ThrowIfNull(codigos);
        string[] elegidos = codigos.Length == 0 ? _grafo.Vertices() : codigos;
        ArgumentOutOfRangeException.ThrowIfGreaterThan(elegidos.Length, MaximoNodosEnMatriz, nameof(codigos));
        foreach (string codigo in elegidos)
        {
            ExigirNodo(codigo, "de la matriz");
        }

        string[,] celdas = CeldasMatriz(elegidos, out int ancho);
        int k = elegidos.Length;
        var texto = new StringBuilder();
        texto.Append(string.Empty.PadRight(ancho));
        for (int j = 0; j < k; j++)
        {
            texto.Append(" | ").Append(elegidos[j].PadLeft(ancho));
        }

        texto.AppendLine();
        texto.Append('-', ancho);
        for (int j = 0; j < k; j++)
        {
            texto.Append("-+-").Append('-', ancho);
        }

        for (int i = 0; i < k; i++)
        {
            texto.AppendLine();
            texto.Append(elegidos[i].PadRight(ancho));
            for (int j = 0; j < k; j++)
            {
                texto.Append(" | ").Append(celdas[i, j].PadLeft(ancho));
            }
        }

        return texto.ToString();
    }

    /// <summary>Celda [i, j]: "0" en la diagonal, el peso de la arista directa o "-". <paramref name="ancho"/> = celda o codigo mas largo. O(k^2 · g).</summary>
    private string[,] CeldasMatriz(string[] elegidos, out int ancho)
    {
        int k = elegidos.Length;
        var celdas = new string[k, k];
        ancho = 1;
        for (int i = 0; i < k; i++)
        {
            ancho = Math.Max(ancho, elegidos[i].Length);
            for (int j = 0; j < k; j++)
            {
                celdas[i, j] = i == j ? "0"
                    : _grafo.ExisteArista(elegidos[i], elegidos[j]) ? _grafo.ObtenerPeso(elegidos[i], elegidos[j]).ToString("0.##", CultureInfo.InvariantCulture)
                    : "-";
                ancho = Math.Max(ancho, celdas[i, j].Length);
            }
        }

        return celdas;
    }

    private void ExigirNodo(string codigo, string papel)
    {
        ArgumentNullException.ThrowIfNull(codigo);
        if (!_nodos.Contiene(codigo))
        {
            throw new ClaveNoEncontradaException($"El nodo {papel} '{codigo}' no existe en la red.");
        }
    }

    /// <summary>Adaptador de solo lectura: delega las consultas y no expone el grafo real.</summary>
    private sealed class GrafoSoloLectura : IGrafoLectura<string>
    {
        private readonly GrafoPonderado<string> _grafo;

        public GrafoSoloLectura(GrafoPonderado<string> grafo)
        {
            _grafo = grafo;
        }

        public int CantidadVertices => _grafo.CantidadVertices;

        public int CantidadAristas => _grafo.CantidadAristas;

        public bool ContieneVertice(string vertice) => _grafo.ContieneVertice(vertice);

        public bool ExisteArista(string origen, string destino) => _grafo.ExisteArista(origen, destino);

        public double ObtenerPeso(string origen, string destino) => _grafo.ObtenerPeso(origen, destino);

        public string[] Vecinos(string vertice) => _grafo.Vecinos(vertice);

        public string[] Vertices() => _grafo.Vertices();
    }
}
