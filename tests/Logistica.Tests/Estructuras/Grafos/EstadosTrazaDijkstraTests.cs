using Logistica.Estructuras.NoLineales.Grafos;
using Logistica.Estructuras.NoLineales.Grafos.Algoritmos;

namespace Logistica.Tests.Estructuras.Grafos;

/// <summary>
/// Reproduccion de la traza de Dijkstra (W2): pasos + 1 estados con distancias, predecesores, visitados y la cola de
/// prioridad (con entradas obsoletas). La cola se contrasta con una simulacion independiente con una List de .NET
/// (solo las pruebas pueden usar colecciones nativas).
/// </summary>
public class EstadosTrazaDijkstraTests
{
    private static GrafoPonderado<string> GrafoCormen()
    {
        var g = new GrafoPonderado<string>();
        foreach (string v in new[] { "s", "t", "x", "y", "z" })
        {
            g.AgregarVertice(v);
        }

        g.AgregarArista("s", "t", 10);
        g.AgregarArista("s", "y", 5);
        g.AgregarArista("t", "x", 1);
        g.AgregarArista("t", "y", 2);
        g.AgregarArista("y", "t", 3);
        g.AgregarArista("y", "x", 9);
        g.AgregarArista("y", "z", 2);
        g.AgregarArista("x", "z", 4);
        g.AgregarArista("z", "x", 6);
        g.AgregarArista("z", "s", 7);
        return g;
    }

    private static GrafoPonderado<int> GrafoAleatorio(int vertices, int aristas, int semilla)
    {
        var azar = new Random(semilla);
        var g = new GrafoPonderado<int>();
        for (int i = 0; i < vertices; i++)
        {
            g.AgregarVertice(i);
        }

        for (int k = 0; k < aristas; k++)
        {
            int a = azar.Next(vertices);
            int b = azar.Next(vertices);
            if (a != b)
            {
                g.AgregarArista(a, b, 1 + (azar.NextDouble() * 20)); // pesos reales: sin empates de distancia
            }
        }

        return g;
    }

    [Fact]
    public void Reproducir_GrafoDeCormen_PasosMasUnoEstadosYOrdenSYZTX()
    {
        ResultadoDijkstra<string> r = Dijkstra.Calcular(GrafoCormen(), "s", registrarTraza: true);

        EstadoTrazaDijkstra<string>[] estados = r.Reproducir();

        Assert.Equal(r.Traza.Length + 1, estados.Length);
        Assert.Equal(new[] { "s", "y", "z", "t", "x" }, r.Traza.Select(p => p.VerticeExtraido).ToArray());
        string[] vertices = r.Vertices();
        for (int k = 0; k < estados.Length; k++)
        {
            Assert.Equal(k, estados[k].NumeroPaso);
            Assert.Equal(k, estados[k].Visitados.Count(v => v)); // un vertice definitivo mas por paso
        }

        for (int k = 1; k < estados.Length; k++)
        {
            int extraido = Array.IndexOf(vertices, r.Traza[k - 1].VerticeExtraido);
            Assert.False(estados[k - 1].Visitados[extraido]);
            Assert.True(estados[k].Visitados[extraido]);
        }
    }

    [Fact]
    public void Reproducir_EstadoInicial_SoloElOrigenEnLaColaYDistanciasInfinitas()
    {
        ResultadoDijkstra<string> r = Dijkstra.Calcular(GrafoCormen(), "s", registrarTraza: true);

        EstadoTrazaDijkstra<string> inicial = r.Reproducir()[0];

        Assert.Equal(new[] { 0, double.PositiveInfinity, double.PositiveInfinity, double.PositiveInfinity, double.PositiveInfinity }, inicial.Distancias);
        Assert.Equal(new[] { -1, -1, -1, -1, -1 }, inicial.Predecesores);
        Assert.Equal(new[] { new EntradaColaDijkstra<string>("s", 0, false) }, inicial.Cola);
        Assert.Equal(0, inicial.EntradasDescartadas);
    }

    [Fact]
    public void Reproducir_UltimoEstado_CoincideConDistanciaAYPredecesores()
    {
        GrafoPonderado<string> g = GrafoCormen();
        ResultadoDijkstra<string> r = Dijkstra.Calcular(g, "s", registrarTraza: true);

        EstadoTrazaDijkstra<string> final = r.Reproducir()[^1];

        string[] vertices = r.Vertices();
        for (int i = 0; i < vertices.Length; i++)
        {
            Assert.Equal(r.DistanciaA(vertices[i]), final.Distancias[i]);
            string[] camino = r.CaminoHacia(vertices[i]);
            int esperado = camino.Length < 2 ? -1 : Array.IndexOf(vertices, camino[^2]);
            Assert.Equal(esperado, final.Predecesores[i]);
        }
    }

    [Fact]
    public void Reproducir_GrafoDeCormen_TresEntradasObsoletasAlFinal()
    {
        ResultadoDijkstra<string> r = Dijkstra.Calcular(GrafoCormen(), "s", registrarTraza: true);

        EstadoTrazaDijkstra<string> final = r.Reproducir()[^1];

        // Tras extraer x (9) quedan t:10, x:13 y x:14, todas obsoletas: se descartan al vaciar la cola.
        Assert.Equal(
            new[]
            {
                new EntradaColaDijkstra<string>("t", 10, true),
                new EntradaColaDijkstra<string>("x", 13, true),
                new EntradaColaDijkstra<string>("x", 14, true),
            },
            final.Cola);
        Assert.Equal(3, r.EntradasDescartadas);
        Assert.Equal(3, final.Cola.Count(e => e.Obsoleta));

        // Tras el paso 2 (extrae y): t mejoro de 10 a 8, asi que la entrada t:10 ya es obsoleta pero sigue en la cola.
        EntradaColaDijkstra<string>[] cola2 = r.Reproducir()[2].Cola;
        Assert.Equal(new[] { ("z", 7.0, false), ("t", 8.0, false), ("t", 10.0, true), ("x", 14.0, false) }, cola2.Select(e => (e.Vertice, e.Distancia, e.Obsoleta)).ToArray());
    }

    [Theory]
    [InlineData(5, 0)]
    [InlineData(12, 1)]
    [InlineData(40, 2)]
    [InlineData(80, 3)]
    public void Reproducir_ColaDeCadaEstado_IgualALaDeUnaSimulacionIndependiente(int vertices, int semilla)
    {
        GrafoPonderado<int> g = GrafoAleatorio(vertices, vertices * 4, semilla);

        ResultadoDijkstra<int> r = Dijkstra.Calcular(g, 0, registrarTraza: true);

        List<List<(int Vertice, double Distancia, bool Obsoleta)>> esperadas = SimularColas(g, 0);
        EstadoTrazaDijkstra<int>[] estados = r.Reproducir();
        Assert.Equal(esperadas.Count, estados.Length);
        for (int k = 0; k < estados.Length; k++)
        {
            var reportada = estados[k].Cola.Select(e => (e.Vertice, e.Distancia, e.Obsoleta)).OrderBy(e => e.Distancia).ThenBy(e => e.Vertice).ToList();
            var esperada = esperadas[k].OrderBy(e => e.Distancia).ThenBy(e => e.Vertice).ToList();
            Assert.Equal(esperada, reportada);
            Assert.True(estados[k].Cola.Select(e => e.Distancia).SequenceEqual(estados[k].Cola.Select(e => e.Distancia).Order()), "La cola debe venir ordenada por distancia");
        }
    }

    [Fact]
    public void Reproducir_SinTraza_ArreglosVacios()
    {
        ResultadoDijkstra<string> r = Dijkstra.Calcular(GrafoCormen(), "s");

        Assert.Empty(r.Reproducir());
        Assert.Equal(new[] { "s", "t", "x", "y", "z" }, r.Vertices());
    }

    [Fact]
    public void Reproducir_CopiasDefensivas_ModificarlasNoAlteraElResultado()
    {
        ResultadoDijkstra<string> r = Dijkstra.Calcular(GrafoCormen(), "s", registrarTraza: true);
        EstadoTrazaDijkstra<string> estado = r.Reproducir()[1];

        estado.Distancias[0] = 99;
        estado.Predecesores[0] = 99;
        estado.Visitados[0] = false;
        r.Reproducir()[0] = estado;
        r.Vertices()[0] = "cambio";

        Assert.Equal(0, r.Reproducir()[1].Distancias[0]);
        Assert.Equal(-1, r.Reproducir()[1].Predecesores[0]);
        Assert.True(r.Reproducir()[1].Visitados[0]);
        Assert.Equal(0, r.Reproducir()[0].NumeroPaso);
        Assert.Equal("s", r.Vertices()[0]);
    }

    /// <summary>
    /// Costo cero sin traza: un grafo con n pasos (camino 0 -&gt; 1 -&gt; ... -&gt; n-1) asigna lo mismo que uno con los mismos
    /// n vertices y un solo paso (sin aristas). Con traza, la diferencia crece con los pasos (fotografias).
    /// </summary>
    [Fact]
    public void Calcular_SinTraza_NoAsignaMemoriaPorPaso()
    {
        const int N = 300;
        GrafoPonderado<int> camino = Cadena(N, conAristas: true);
        GrafoPonderado<int> aislado = Cadena(N, conAristas: false);
        Bytes(camino, false);
        Bytes(aislado, false);
        Bytes(camino, true); // calentamiento (JIT)

        long conPasos = Bytes(camino, false);
        long unPaso = Bytes(aislado, false);
        long conTraza = Bytes(camino, true);

        Assert.Equal(unPaso, conPasos);
        Assert.True(conTraza > conPasos + (N * 8L * N), $"con traza {conTraza} B, sin traza {conPasos} B");
    }

    private static GrafoPonderado<int> Cadena(int n, bool conAristas)
    {
        var g = new GrafoPonderado<int>();
        for (int i = 0; i < n; i++)
        {
            g.AgregarVertice(i);
            if (conAristas && i > 0)
            {
                g.AgregarArista(i - 1, i, 1);
            }
        }

        return g;
    }

    private static long Bytes(GrafoPonderado<int> grafo, bool traza)
    {
        long antes = GC.GetAllocatedBytesForCurrentThread();
        ResultadoDijkstra<int> r = Dijkstra.Calcular(grafo, 0, traza);
        long bytes = GC.GetAllocatedBytesForCurrentThread() - antes;
        GC.KeepAlive(r);
        return bytes;
    }

    /// <summary>Dijkstra perezoso con una List de .NET (extrae el minimo con MinBy): contenido de la cola al inicio y tras cada paso valido.</summary>
    private static List<List<(int Vertice, double Distancia, bool Obsoleta)>> SimularColas(GrafoPonderado<int> g, int origen)
    {
        int n = g.CantidadVertices;
        var distancia = Enumerable.Repeat(double.PositiveInfinity, n).ToArray();
        var visitado = new bool[n];
        var cola = new List<(int Vertice, double Distancia)> { (origen, 0) };
        distancia[origen] = 0;
        var fotos = new List<List<(int, double, bool)>>();
        void Foto() => fotos.Add(cola.Select(e => (e.Vertice, e.Distancia, visitado[e.Vertice] || e.Distancia > distancia[e.Vertice])).ToList());
        Foto();
        while (cola.Count > 0)
        {
            var menor = cola.MinBy(e => e.Distancia);
            cola.Remove(menor);
            if (visitado[menor.Vertice] || menor.Distancia > distancia[menor.Vertice])
            {
                continue;
            }

            visitado[menor.Vertice] = true;
            foreach (int v in g.Vecinos(menor.Vertice).Where(v => !visitado[v]))
            {
                double candidata = menor.Distancia + g.ObtenerPeso(menor.Vertice, v);
                if (candidata < distancia[v])
                {
                    distancia[v] = candidata;
                    cola.Add((v, candidata));
                }
            }

            Foto();
        }

        return fotos;
    }
}
