using Logistica.Estructuras.Contratos;
using Logistica.Estructuras.Excepciones;
using Logistica.Estructuras.Lineales;
using Logistica.Estructuras.NoLineales.Hash;

namespace Logistica.Estructuras.NoLineales.Grafos;

/// <summary>
/// Grafo DIRIGIDO y PONDERADO representado con LISTA DE ADYACENCIA. Modela la red logistica: vertices =
/// nodos de distribucion (almacenes, centros, puntos de entrega) y aristas = tramos viales con su costo.
/// </summary>
/// <remarks>
/// <para>Representacion interna (reutiliza las estructuras propias del proyecto):</para>
/// <list type="bullet">
/// <item><c>_vertices</c>: <see cref="ArregloDinamico{T}"/> que asigna a cada vertice un indice interno 0..V-1 (orden de insercion).</item>
/// <item><c>_indices</c>: <see cref="TablaHash{TClave, TValor}"/> vertice -> indice, para traducir en O(1) promedio.</item>
/// <item><c>_adyacencia</c>: <see cref="ArregloDinamico{T}"/> de <see cref="ListaEnlazada{T}"/> de <see cref="AristaPonderada"/>;
/// la lista de la posicion i contiene las aristas que SALEN del vertice i.</item>
/// </list>
/// <para>
/// Por que lista y no matriz de adyacencia: una red vial es DISPERSA (cada nodo conecta con pocos vecinos,
/// E es del orden de V). La lista usa O(V + E) de memoria y recorrer los vecinos de u cuesta O(grado(u));
/// la matriz usaria O(V^2) siempre y recorrer vecinos costaria O(V). Dijkstra recorre todas las listas una vez.
/// </para>
/// <para>
/// ARISTAS PARALELAS: no se admiten. <see cref="AgregarArista"/> sobre un par origen -> destino que ya existe
/// REEMPLAZA el peso (y no cambia <see cref="CantidadAristas"/>). Asi "actualizar el costo de un tramo"
/// (trafico, obra) es la misma operacion que crearlo, y la matriz de adyacencia queda bien definida.
/// Ademas, para caminos minimos solo importaria la paralela de menor peso.
/// </para>
/// <para>BUCLES (v -> v) se permiten con peso &gt;= 0; nunca mejoran un camino minimo.</para>
/// <para>Espacio total: O(V + E).</para>
/// </remarks>
/// <typeparam name="T">Tipo del vertice (no nulo); debe tener igualdad y dispersion coherentes.</typeparam>
public sealed class GrafoPonderado<T> : IGrafo<T>
    where T : notnull
{
    private readonly ArregloDinamico<T> _vertices = new();
    private readonly ArregloDinamico<ListaEnlazada<AristaPonderada>> _adyacencia = new();
    private readonly TablaHash<T, int> _indices;
    private int _cantidadAristas;

    /// <summary>Crea un grafo vacio.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    /// <param name="comparadorIgualdad">Igualdad de vertices; si es <c>null</c>, la de por defecto del tipo.</param>
    public GrafoPonderado(IEqualityComparer<T>? comparadorIgualdad = null)
    {
        _indices = new TablaHash<T, int>(comparadorIgualdad: comparadorIgualdad);
    }

    /// <summary>Numero de vertices (V).</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public int CantidadVertices => _vertices.Contar;

    /// <summary>Numero de aristas dirigidas (E). Una calle de doble sentido cuenta 2; un bucle, 1.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public int CantidadAristas => _cantidadAristas;

    /// <summary>Agrega un vertice aislado con el siguiente indice interno.</summary>
    /// <remarks>Tiempo O(1) amortizado (arreglo dinamico + tabla hash), espacio O(1) amortizado.</remarks>
    /// <param name="vertice">Vertice nuevo.</param>
    /// <exception cref="ClaveDuplicadaException">Si el vertice ya existe.</exception>
    /// <exception cref="ArgumentNullException">Si el vertice es <c>null</c>.</exception>
    public void AgregarVertice(T vertice)
    {
        if (vertice is null)
        {
            throw new ArgumentNullException(nameof(vertice));
        }

        if (_indices.Contiene(vertice))
        {
            throw new ClaveDuplicadaException($"El vertice '{vertice}' ya existe en el grafo.");
        }

        _indices.Agregar(vertice, _vertices.Contar);
        _vertices.Agregar(vertice);
        _adyacencia.Agregar(new ListaEnlazada<AristaPonderada>());
    }

    /// <summary>Indica si el vertice existe.</summary>
    /// <remarks>Tiempo O(1) promedio, espacio O(1).</remarks>
    /// <param name="vertice">Vertice a buscar.</param>
    /// <returns><c>true</c> si existe.</returns>
    /// <exception cref="ArgumentNullException">Si el vertice es <c>null</c>.</exception>
    public bool ContieneVertice(T vertice) => _indices.Contiene(vertice);

    /// <summary>Agrega la arista origen -> destino o reemplaza su peso si ya existe (sin aristas paralelas).</summary>
    /// <remarks>Tiempo O(g) (recorre la lista de origen buscando la arista), espacio O(1) (un nodo).</remarks>
    /// <param name="origen">Vertice de origen.</param>
    /// <param name="destino">Vertice de destino.</param>
    /// <param name="peso">Peso finito y mayor o igual a 0.</param>
    /// <exception cref="ArgumentOutOfRangeException">Si el peso es negativo, NaN o infinito.</exception>
    /// <exception cref="ClaveNoEncontradaException">Si algun vertice no existe.</exception>
    public void AgregarArista(T origen, T destino, double peso)
    {
        ValidarPeso(peso);
        int i = IndiceDe(origen);
        int j = IndiceDe(destino);
        ListaEnlazada<AristaPonderada> salientes = _adyacencia[i];
        NodoLista<AristaPonderada>? nodo = BuscarNodoArista(salientes, j);
        if (nodo is not null)
        {
            nodo.Valor = new AristaPonderada(j, peso); // reemplazo: no hay aristas paralelas
            return;
        }

        salientes.AgregarAlFinal(new AristaPonderada(j, peso));
        _cantidadAristas++;
    }

    /// <summary>Agrega (o reemplaza) a -> b y b -> a con el mismo peso: una calle de doble sentido.</summary>
    /// <remarks>
    /// Tiempo O(g(a) + g(b)), espacio O(1). Si a == b se agrega un solo bucle. Se valida todo antes de modificar,
    /// asi que si falla no queda media calle agregada.
    /// </remarks>
    /// <param name="a">Un extremo.</param>
    /// <param name="b">El otro extremo.</param>
    /// <param name="peso">Peso finito y mayor o igual a 0.</param>
    /// <exception cref="ArgumentOutOfRangeException">Si el peso es negativo, NaN o infinito.</exception>
    /// <exception cref="ClaveNoEncontradaException">Si algun vertice no existe.</exception>
    public void AgregarAristaBidireccional(T a, T b, double peso)
    {
        ValidarPeso(peso);
        IndiceDe(a);
        IndiceDe(b);
        AgregarArista(a, b, peso);
        AgregarArista(b, a, peso);
    }

    /// <summary>Elimina la arista origen -> destino (desenlaza su nodo de la lista de adyacencia).</summary>
    /// <remarks>Tiempo O(g), espacio O(1).</remarks>
    /// <param name="origen">Vertice de origen.</param>
    /// <param name="destino">Vertice de destino.</param>
    /// <returns><c>true</c> si se elimino; <c>false</c> si no habia arista.</returns>
    /// <exception cref="ClaveNoEncontradaException">Si algun vertice no existe.</exception>
    public bool EliminarArista(T origen, T destino)
    {
        int i = IndiceDe(origen);
        int j = IndiceDe(destino);
        ListaEnlazada<AristaPonderada> salientes = _adyacencia[i];
        NodoLista<AristaPonderada>? nodo = BuscarNodoArista(salientes, j);
        if (nodo is null)
        {
            return false;
        }

        // Como no hay paralelas, la unica arista con ese destino es exactamente nodo.Valor.
        salientes.Eliminar(nodo.Valor);
        _cantidadAristas--;
        return true;
    }

    /// <summary>Indica si existe la arista origen -> destino.</summary>
    /// <remarks>Tiempo O(g), espacio O(1).</remarks>
    /// <param name="origen">Vertice de origen.</param>
    /// <param name="destino">Vertice de destino.</param>
    /// <returns><c>true</c> si existe.</returns>
    /// <exception cref="ClaveNoEncontradaException">Si algun vertice no existe.</exception>
    public bool ExisteArista(T origen, T destino) =>
        BuscarNodoArista(_adyacencia[IndiceDe(origen)], IndiceDe(destino)) is not null;

    /// <summary>Devuelve el peso de la arista origen -> destino.</summary>
    /// <remarks>Tiempo O(g), espacio O(1).</remarks>
    /// <param name="origen">Vertice de origen.</param>
    /// <param name="destino">Vertice de destino.</param>
    /// <returns>El peso de la arista.</returns>
    /// <exception cref="ClaveNoEncontradaException">Si algun vertice no existe o no hay arista entre ellos.</exception>
    public double ObtenerPeso(T origen, T destino)
    {
        NodoLista<AristaPonderada> nodo = BuscarNodoArista(_adyacencia[IndiceDe(origen)], IndiceDe(destino))
            ?? throw new ClaveNoEncontradaException($"No existe la arista '{origen}' -> '{destino}'.");
        return nodo.Valor.Peso;
    }

    /// <summary>Devuelve los destinos de las aristas salientes, en el orden en que se agregaron.</summary>
    /// <remarks>Tiempo O(g), espacio O(g).</remarks>
    /// <param name="vertice">Vertice de origen.</param>
    /// <returns>Arreglo nuevo con los vecinos (incluye al propio vertice si tiene bucle).</returns>
    /// <exception cref="ClaveNoEncontradaException">Si el vertice no existe.</exception>
    public T[] Vecinos(T vertice)
    {
        ListaEnlazada<AristaPonderada> salientes = _adyacencia[IndiceDe(vertice)];
        var vecinos = new T[salientes.Contar];
        int k = 0;
        for (NodoLista<AristaPonderada>? n = salientes.Cabeza; n is not null; n = n.Siguiente)
        {
            vecinos[k++] = _vertices[n.Valor.Destino];
        }

        return vecinos;
    }

    /// <summary>Devuelve todos los vertices en orden de insercion (= orden de sus indices internos).</summary>
    /// <remarks>Tiempo O(V), espacio O(V).</remarks>
    /// <returns>Arreglo nuevo con los vertices.</returns>
    public T[] Vertices() => _vertices.ACopiaArreglo();

    /// <summary>
    /// Exporta la red como MATRIZ DE ADYACENCIA V x V, con filas y columnas en el orden de <see cref="Vertices"/>:
    /// <c>m[i, j]</c> = peso de i -> j; <see cref="double.PositiveInfinity"/> si no hay arista; 0 en la diagonal
    /// (costo de quedarse en el mismo nodo; los bucles no se reflejan en la matriz).
    /// </summary>
    /// <remarks>
    /// Tiempo O(V^2 + E), espacio O(V^2). SOLO para visualizar la red en forma tabular (demostracion y
    /// reporte): para V = 10,000 serian 800 MB. Los algoritmos trabajan siempre con la lista de adyacencia.
    /// </remarks>
    /// <returns>Matriz nueva de V x V.</returns>
    public double[,] ExportarMatrizAdyacencia()
    {
        int v = _vertices.Contar;
        var matriz = new double[v, v];
        for (int i = 0; i < v; i++)
        {
            for (int j = 0; j < v; j++)
            {
                matriz[i, j] = i == j ? 0.0 : double.PositiveInfinity;
            }

            for (NodoLista<AristaPonderada>? n = _adyacencia[i].Cabeza; n is not null; n = n.Siguiente)
            {
                if (n.Valor.Destino != i)
                {
                    matriz[i, n.Valor.Destino] = n.Valor.Peso;
                }
            }
        }

        return matriz;
    }

    // ---------------- Acceso interno para los algoritmos (mismo ensamblado) ----------------

    /// <summary>Traduce un vertice a su indice interno. O(1) promedio.</summary>
    /// <exception cref="ClaveNoEncontradaException">Si el vertice no existe.</exception>
    internal int IndiceDe(T vertice)
    {
        if (vertice is null)
        {
            throw new ArgumentNullException(nameof(vertice));
        }

        if (!_indices.IntentarObtener(vertice, out int indice))
        {
            throw new ClaveNoEncontradaException($"El vertice '{vertice}' no existe en el grafo.");
        }

        return indice;
    }

    /// <summary>Vertice con el indice interno dado. O(1).</summary>
    internal T VerticeEn(int indice) => _vertices[indice];

    /// <summary>Primer nodo de la lista de aristas que salen del vertice con el indice dado. O(1).</summary>
    internal NodoLista<AristaPonderada>? PrimeraAristaDe(int indice) => _adyacencia[indice].Cabeza;

    private static NodoLista<AristaPonderada>? BuscarNodoArista(ListaEnlazada<AristaPonderada> salientes, int destino)
    {
        for (NodoLista<AristaPonderada>? n = salientes.Cabeza; n is not null; n = n.Siguiente)
        {
            if (n.Valor.Destino == destino)
            {
                return n;
            }
        }

        return null;
    }

    private static void ValidarPeso(double peso)
    {
        if (!double.IsFinite(peso) || peso < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(peso),
                peso,
                "El peso debe ser un numero finito mayor o igual a 0 (Dijkstra no admite pesos negativos).");
        }
    }
}
