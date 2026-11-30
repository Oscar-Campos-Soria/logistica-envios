namespace Logistica.Estructuras.NoLineales.Grafos.Algoritmos;

/// <summary>
/// Fotografia del estado de Dijkstra tras un paso de la traza (o el estado inicial, paso 0): distancias, predecesores
/// y visitados por indice de vertice (el orden de <see cref="ResultadoDijkstra{T}.Vertices"/>) y el contenido de la
/// cola de prioridad ordenado por distancia, con las entradas obsoletas marcadas. Inmutable: las propiedades devuelven copias.
/// </summary>
/// <remarks>Espacio O(V + q), con q = entradas en la cola en ese momento (q &lt;= E + 1).</remarks>
/// <typeparam name="T">Tipo del vertice.</typeparam>
public sealed class EstadoTrazaDijkstra<T>
    where T : notnull
{
    private readonly double[] _distancias;
    private readonly int[] _predecesores;
    private readonly bool[] _visitados;
    private readonly EntradaColaDijkstra<T>[] _cola;

    /// <summary>Copia los arreglos del estado de trabajo en este momento. O(V).</summary>
    internal EstadoTrazaDijkstra(int numeroPaso, EstadoDijkstra<T> estado, EntradaColaDijkstra<T>[] cola)
    {
        NumeroPaso = numeroPaso;
        _distancias = (double[])estado.Distancias.Clone();
        _predecesores = (int[])estado.Predecesores.Clone();
        _visitados = (bool[])estado.Visitados.Clone();
        _cola = cola;
        EntradasDescartadas = estado.EntradasDescartadas;
    }

    /// <summary>Paso tras el cual se tomo la fotografia; 0 = estado inicial (solo el origen en la cola).</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public int NumeroPaso { get; }

    /// <summary>Entradas obsoletas descartadas desde el inicio hasta este estado.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public int EntradasDescartadas { get; }

    /// <summary>Distancia tentativa por indice de vertice (<see cref="double.PositiveInfinity"/> si aun no se alcanza). Copia.</summary>
    /// <remarks>Tiempo O(V), espacio O(V).</remarks>
    public double[] Distancias => (double[])_distancias.Clone();

    /// <summary>Indice del predecesor por indice de vertice (-1 si no tiene: origen o aun no alcanzado). Copia.</summary>
    /// <remarks>Tiempo O(V), espacio O(V).</remarks>
    public int[] Predecesores => (int[])_predecesores.Clone();

    /// <summary>Vertices cuya distancia ya es definitiva. Copia.</summary>
    /// <remarks>Tiempo O(V), espacio O(V).</remarks>
    public bool[] Visitados => (bool[])_visitados.Clone();

    /// <summary>Contenido de la cola de prioridad ordenado por distancia (orden estable), con las obsoletas marcadas. Copia.</summary>
    /// <remarks>Tiempo O(q), espacio O(q).</remarks>
    public EntradaColaDijkstra<T>[] Cola => (EntradaColaDijkstra<T>[])_cola.Clone();
}
