using Logistica.Estructuras.Lineales;
using Logistica.Estructuras.Ordenamiento;

namespace Logistica.Estructuras.NoLineales.Grafos.Algoritmos;

/// <summary>
/// Estado de trabajo de una ejecucion de Dijkstra: arreglos de distancias, predecesores, peso desde el predecesor y
/// visitados (todos de tamano V), la cola de prioridad y, opcionalmente, la traza. Separa los DATOS del algoritmo
/// (<see cref="Dijkstra"/>) y de las consultas sobre el resultado (<see cref="ResultadoDijkstra{T}"/>).
/// </summary>
/// <remarks>Espacio O(V) en arreglos + hasta O(E) entradas en la cola (+ O(V + E) con traza).</remarks>
/// <typeparam name="T">Tipo del vertice.</typeparam>
internal sealed class EstadoDijkstra<T>
    where T : notnull
{
    /// <summary>Inicializa distancias en +infinito, predecesores en -1 y el origen en 0 dentro de la cola. O(V).</summary>
    public EstadoDijkstra(int vertices, int indiceOrigen, bool registrarTraza)
    {
        IndiceOrigen = indiceOrigen;
        Distancias = new double[vertices];
        Predecesores = new int[vertices];
        PesoDesdePredecesor = new double[vertices];
        Visitados = new bool[vertices];
        for (int i = 0; i < vertices; i++)
        {
            Distancias[i] = double.PositiveInfinity;
            Predecesores[i] = -1;
        }

        Traza = registrarTraza ? new ArregloDinamico<PasoDijkstra<T>>() : null;
        Estados = registrarTraza ? new ArregloDinamico<EstadoTrazaDijkstra<T>>() : null;
        Distancias[indiceOrigen] = 0;
        Cola.Encolar(indiceOrigen, 0);
    }

    public int IndiceOrigen { get; }

    public double[] Distancias { get; }

    public int[] Predecesores { get; }

    public double[] PesoDesdePredecesor { get; }

    public bool[] Visitados { get; }

    public ColaPrioridad<int, double> Cola { get; } = new();

    public ArregloDinamico<PasoDijkstra<T>>? Traza { get; }

    /// <summary>Fotografias del estado: la inicial y una tras cada paso (solo con traza).</summary>
    public ArregloDinamico<EstadoTrazaDijkstra<T>>? Estados { get; }

    public int EntradasDescartadas { get; set; }

    /// <summary>
    /// Agrega una fotografia del estado actual (copias de los arreglos y de la cola ordenada por distancia). Solo se llama
    /// con traza. Tiempo O(V + q log q), espacio O(V + q), con q = entradas en la cola.
    /// </summary>
    public void Fotografiar(GrafoPonderado<T> grafo)
    {
        EntradaMonticulo<int, double>[] instantanea = Cola.Instantanea();
        var cola = new EntradaColaDijkstra<T>[instantanea.Length];
        for (int i = 0; i < cola.Length; i++)
        {
            (int v, double d) = (instantanea[i].Elemento, instantanea[i].Prioridad);
            cola[i] = new EntradaColaDijkstra<T>(grafo.VerticeEn(v), d, EsObsoleta(v, d));
        }

        MergeSort.Ordenar(cola, cola.Length, PorDistancia.Instancia);
        Estados!.Agregar(new EstadoTrazaDijkstra<T>(Traza!.Contar, this, cola));
    }

    /// <summary>Eliminacion perezosa: la entrada desencolada pertenece a una distancia que ya se mejoro (o el vertice ya es definitivo).</summary>
    public bool EsObsoleta(int vertice, double distancia) => Visitados[vertice] || distancia > Distancias[vertice];

    /// <summary>Orden de las entradas de la cola por distancia (la prioridad del monticulo).</summary>
    private sealed class PorDistancia : IComparer<EntradaColaDijkstra<T>>
    {
        public static readonly PorDistancia Instancia = new();

        public int Compare(EntradaColaDijkstra<T> x, EntradaColaDijkstra<T> y) => x.Distancia.CompareTo(y.Distancia);
    }
}
