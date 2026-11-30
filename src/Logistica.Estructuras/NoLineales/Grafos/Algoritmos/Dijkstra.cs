using Logistica.Estructuras.Lineales;

namespace Logistica.Estructuras.NoLineales.Grafos.Algoritmos;

/// <summary>
/// Algoritmo de Dijkstra (1959): caminos minimos desde UN origen hacia todos los vertices de un grafo
/// dirigido con pesos NO NEGATIVOS (el grafo ya lo garantiza al validar los pesos).
/// </summary>
/// <remarks>
/// <para>
/// Idea: se mantiene una frontera ordenada por distancia tentativa (cola de prioridad minima). En cada paso se
/// extrae el vertice u de menor distancia; como no hay pesos negativos, ningun camino posterior puede mejorarla,
/// asi que dist(u) queda DEFINITIVA. Luego se RELAJA cada arista u -> v: si dist(u) + w &lt; dist(v), se actualiza
/// dist(v), su predecesor y se encola v con la nueva distancia.
/// </para>
/// <para>
/// ELIMINACION PEREZOSA: nuestra <see cref="ColaPrioridad{TElemento, TPrioridad}"/> no tiene "disminuir clave".
/// En vez de modificar la entrada de v, se encola una entrada NUEVA con la distancia menor; la vieja queda dentro.
/// Al desencolar, si la distancia de la entrada es mayor que la registrada (o el vertice ya fue visitado), la
/// entrada es OBSOLETA y se descarta. La cola puede llegar a tener hasta E entradas.
/// </para>
/// <para>
/// Complejidad: tiempo O((V + E) log V). Con eliminacion perezosa la cola llega a E elementos, asi que cada
/// operacion cuesta O(log E) y el total es O((V + E) log E); es equivalente porque E &lt;= V^2 implica
/// log E &lt;= 2 log V. Espacio O(V + E): arreglos de tamano V (distancias, predecesores, visitados) y hasta E
/// entradas en la cola. Con traza, espacio adicional O(V + E) (un paso por vertice, una relajacion por arista).
/// </para>
/// </remarks>
public static class Dijkstra
{
    /// <summary>Calcula las distancias minimas y los predecesores desde <paramref name="origen"/>.</summary>
    /// <remarks>Tiempo O((V + E) log V); espacio O(V + E).</remarks>
    /// <typeparam name="T">Tipo del vertice.</typeparam>
    /// <param name="grafo">Grafo con pesos no negativos.</param>
    /// <param name="origen">Vertice de partida.</param>
    /// <param name="registrarTraza">Si es <c>true</c>, guarda cada paso y relajacion (para la demostracion).</param>
    /// <returns>Resultado consultable: distancias, caminos y hoja de ruta.</returns>
    /// <exception cref="ArgumentNullException">Si <paramref name="grafo"/> es <c>null</c>.</exception>
    /// <exception cref="Excepciones.ClaveNoEncontradaException">Si el origen no existe en el grafo.</exception>
    public static ResultadoDijkstra<T> Calcular<T>(GrafoPonderado<T> grafo, T origen, bool registrarTraza = false)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(grafo);
        int indiceOrigen = grafo.IndiceDe(origen);
        int v = grafo.CantidadVertices;

        var distancias = new double[v];
        var predecesores = new int[v];
        var pesoDesdePredecesor = new double[v];
        var visitados = new bool[v];
        for (int i = 0; i < v; i++)
        {
            distancias[i] = double.PositiveInfinity;
            predecesores[i] = -1;
        }

        ArregloDinamico<PasoDijkstra<T>>? traza = registrarTraza ? new ArregloDinamico<PasoDijkstra<T>>() : null;
        int descartadas = 0;
        var cola = new ColaPrioridad<int, double>();
        distancias[indiceOrigen] = 0;
        cola.Encolar(indiceOrigen, 0);

        while (cola.IntentarDesencolar(out int u, out double distanciaU))
        {
            // Eliminacion perezosa: la entrada es de una distancia que ya se mejoro.
            if (visitados[u] || distanciaU > distancias[u])
            {
                descartadas++;
                continue;
            }

            visitados[u] = true;
            ArregloDinamico<RelajacionDijkstra<T>>? relajaciones = traza is null ? null : new ArregloDinamico<RelajacionDijkstra<T>>();

            for (NodoLista<AristaPonderada>? nodo = grafo.PrimeraAristaDe(u); nodo is not null; nodo = nodo.Siguiente)
            {
                AristaPonderada arista = nodo.Valor;
                int vecino = arista.Destino;
                if (visitados[vecino])
                {
                    continue; // su distancia ya es definitiva
                }

                double candidata = distanciaU + arista.Peso;
                double anterior = distancias[vecino];
                bool mejoro = candidata < anterior;
                if (mejoro)
                {
                    distancias[vecino] = candidata;
                    predecesores[vecino] = u;
                    pesoDesdePredecesor[vecino] = arista.Peso;
                    cola.Encolar(vecino, candidata);
                }

                relajaciones?.Agregar(new RelajacionDijkstra<T>(grafo.VerticeEn(vecino), anterior, candidata, mejoro));
            }

            traza?.Agregar(new PasoDijkstra<T>(traza.Contar + 1, grafo.VerticeEn(u), distanciaU, relajaciones!.ACopiaArreglo()));
        }

        return new ResultadoDijkstra<T>(
            grafo,
            indiceOrigen,
            grafo.Vertices(),
            distancias,
            predecesores,
            pesoDesdePredecesor,
            traza?.ACopiaArreglo(),
            descartadas);
    }
}
