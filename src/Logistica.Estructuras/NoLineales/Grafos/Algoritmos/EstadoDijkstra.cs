using Logistica.Estructuras.Lineales;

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

    public int EntradasDescartadas { get; set; }

    /// <summary>Eliminacion perezosa: la entrada desencolada pertenece a una distancia que ya se mejoro (o el vertice ya es definitivo).</summary>
    public bool EsObsoleta(int vertice, double distancia) => Visitados[vertice] || distancia > Distancias[vertice];
}
