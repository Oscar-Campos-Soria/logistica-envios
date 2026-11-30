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
/// entradas en la cola. Con traza, espacio adicional O(V + E) (un paso por vertice, una relajacion por arista) mas
/// O(V · (V + E)) de las fotografias del estado (una por paso, para reproducir la animacion); sin traza no se toma
/// ninguna fotografia ni se asigna memoria por paso.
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
        var estado = new EstadoDijkstra<T>(grafo.CantidadVertices, indiceOrigen, registrarTraza);
        if (registrarTraza)
        {
            estado.Fotografiar(grafo); // estado 0: solo el origen en la cola
        }

        while (estado.Cola.IntentarDesencolar(out int u, out double distanciaU))
        {
            if (estado.EsObsoleta(u, distanciaU))
            {
                estado.EntradasDescartadas++;
                continue;
            }

            estado.Visitados[u] = true; // su distancia queda definitiva
            RelajarAristasSalientes(grafo, estado, u, distanciaU);
        }

        return new ResultadoDijkstra<T>(grafo, estado);
    }

    /// <summary>
    /// Relaja cada arista u -&gt; v hacia un vecino no visitado: si dist(u) + w &lt; dist(v), actualiza dist(v), su
    /// predecesor y encola v con la nueva distancia (la entrada vieja queda y se descartara de forma perezosa).
    /// </summary>
    /// <remarks>Tiempo O(g(u) log E), con g(u) = grado de salida de u.</remarks>
    private static void RelajarAristasSalientes<T>(GrafoPonderado<T> grafo, EstadoDijkstra<T> estado, int u, double distanciaU)
        where T : notnull
    {
        ArregloDinamico<RelajacionDijkstra<T>>? relajaciones = estado.Traza is null ? null : new ArregloDinamico<RelajacionDijkstra<T>>();
        for (NodoLista<AristaPonderada>? nodo = grafo.PrimeraAristaDe(u); nodo is not null; nodo = nodo.Siguiente)
        {
            AristaPonderada arista = nodo.Valor;
            int vecino = arista.Destino;
            if (estado.Visitados[vecino])
            {
                continue;
            }

            double candidata = distanciaU + arista.Peso;
            double anterior = estado.Distancias[vecino];
            bool mejoro = candidata < anterior;
            if (mejoro)
            {
                estado.Distancias[vecino] = candidata;
                estado.Predecesores[vecino] = u;
                estado.PesoDesdePredecesor[vecino] = arista.Peso;
                estado.Cola.Encolar(vecino, candidata);
            }

            relajaciones?.Agregar(new RelajacionDijkstra<T>(grafo.VerticeEn(vecino), anterior, candidata, mejoro));
        }

        if (estado.Traza is not null)
        {
            estado.Traza.Agregar(new PasoDijkstra<T>(estado.Traza.Contar + 1, grafo.VerticeEn(u), distanciaU, relajaciones!.ACopiaArreglo()));
            estado.Fotografiar(grafo); // estado tras el paso: arreglos y cola despues de relajar
        }
    }
}
