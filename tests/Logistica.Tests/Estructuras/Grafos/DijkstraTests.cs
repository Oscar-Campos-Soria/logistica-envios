using Logistica.Estructuras.Excepciones;
using Logistica.Estructuras.NoLineales.Grafos;
using Logistica.Estructuras.NoLineales.Grafos.Algoritmos;
using Xunit.Abstractions;

namespace Logistica.Tests.Estructuras.Grafos;

public class DijkstraTests
{
    private const int SemillaFija = 20261129;
    private readonly ITestOutputHelper _salida;

    public DijkstraTests(ITestOutputHelper salida)
    {
        _salida = salida;
    }

    /// <summary>Grafo de ejemplo de Cormen et al., "Introduction to Algorithms", figura de Dijkstra (5 nodos).</summary>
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

    /// <summary>Verifica que el camino sea valido en el grafo y que la suma de sus pesos sea la distancia.</summary>
    private static void AssertCaminoValido<T>(GrafoPonderado<T> grafo, ResultadoDijkstra<T> r, T destino)
        where T : notnull
    {
        T[] camino = r.CaminoHacia(destino);
        Assert.Equal(r.Origen, camino[0]);
        Assert.Equal(destino, camino[^1]);
        double suma = 0;
        for (int i = 0; i + 1 < camino.Length; i++)
        {
            Assert.True(grafo.ExisteArista(camino[i], camino[i + 1]), $"No existe el tramo {camino[i]} -> {camino[i + 1]}");
            suma += grafo.ObtenerPeso(camino[i], camino[i + 1]);
        }

        Assert.Equal(r.DistanciaA(destino), suma);
    }

    // ---------------- Grafo de Cormen ----------------

    [Theory]
    [InlineData("s", 0)]
    [InlineData("t", 8)]
    [InlineData("x", 9)]
    [InlineData("y", 5)]
    [InlineData("z", 7)]
    public void Calcular_GrafoDeCormen_DistanciasConocidas(string destino, double esperada)
    {
        ResultadoDijkstra<string> r = Dijkstra.Calcular(GrafoCormen(), "s");

        Assert.Equal(esperada, r.DistanciaA(destino));
        Assert.True(r.ExisteCamino(destino));
    }

    [Fact]
    public void CaminoHacia_GrafoDeCormen_SaX_EsSYTX()
    {
        GrafoPonderado<string> g = GrafoCormen();
        ResultadoDijkstra<string> r = Dijkstra.Calcular(g, "s");

        Assert.Equal(new[] { "s", "y", "t", "x" }, r.CaminoHacia("x"));
        foreach (string v in g.Vertices())
        {
            AssertCaminoValido(g, r, v);
        }
    }

    [Fact]
    public void HojaDeRuta_GrafoDeCormen_TramosConPesoYAcumulado()
    {
        ResultadoDijkstra<string> r = Dijkstra.Calcular(GrafoCormen(), "s");

        TramoRuta<string>[] hoja = r.HojaDeRuta("x");

        Assert.Equal(
            new[]
            {
                new TramoRuta<string>("s", "y", 5, 5),
                new TramoRuta<string>("y", "t", 3, 8),
                new TramoRuta<string>("t", "x", 1, 9),
            },
            hoja);
    }

    [Fact]
    public void Traza_GrafoDeCormen_OrdenDeExtraccionSYZTX()
    {
        ResultadoDijkstra<string> r = Dijkstra.Calcular(GrafoCormen(), "s", registrarTraza: true);

        PasoDijkstra<string>[] traza = r.Traza;
        Assert.True(r.TrazaRegistrada);
        Assert.Equal(new[] { "s", "y", "z", "t", "x" }, traza.Select(p => p.VerticeExtraido).ToArray());
        Assert.Equal(new double[] { 0, 5, 7, 8, 9 }, traza.Select(p => p.DistanciaExtraida).ToArray());
        Assert.Equal(new[] { 1, 2, 3, 4, 5 }, traza.Select(p => p.NumeroPaso).ToArray());

        // Paso 2 (extrae y con 5): t mejora 10 -> 8, x inf -> 14, z inf -> 7.
        Assert.Equal(
            new[]
            {
                new RelajacionDijkstra<string>("t", 10, 8, true),
                new RelajacionDijkstra<string>("x", double.PositiveInfinity, 14, true),
                new RelajacionDijkstra<string>("z", double.PositiveInfinity, 7, true),
            },
            traza[1].Relajaciones);

        // Entradas obsoletas: (t,10), (x,14) y (x,13) quedaron en la cola y se descartaron.
        Assert.Equal(3, r.EntradasDescartadas);

        string tabla = r.FormatearTablaTraza();
        Assert.False(string.IsNullOrWhiteSpace(tabla));
        Assert.Contains("Paso", tabla);
        _salida.WriteLine(tabla);
    }

    [Fact]
    public void Traza_NoRegistrada_ArregloVacioYMensaje()
    {
        ResultadoDijkstra<string> r = Dijkstra.Calcular(GrafoCormen(), "s");

        Assert.False(r.TrazaRegistrada);
        Assert.Empty(r.Traza);
        Assert.Contains("no registrada", r.FormatearTablaTraza());
    }

    // ---------------- Bordes ----------------

    [Fact]
    public void Calcular_GrafoNoConexo_DestinoInalcanzable()
    {
        var g = new GrafoPonderado<string>();
        g.AgregarVertice("CEDIS");
        g.AgregarVertice("Sucursal");
        g.AgregarVertice("Isla");
        g.AgregarArista("CEDIS", "Sucursal", 3);
        g.AgregarArista("Isla", "CEDIS", 1); // la isla llega al CEDIS, pero no al reves

        ResultadoDijkstra<string> r = Dijkstra.Calcular(g, "CEDIS");

        Assert.Equal(double.PositiveInfinity, r.DistanciaA("Isla"));
        Assert.False(r.ExisteCamino("Isla"));
        Assert.Throws<CaminoInexistenteException>(() => r.CaminoHacia("Isla"));
        Assert.Throws<CaminoInexistenteException>(() => r.HojaDeRuta("Isla"));
        Assert.Equal(3, r.DistanciaA("Sucursal"));
    }

    [Fact]
    public void Calcular_OrigenInexistente_LanzaClaveNoEncontrada()
    {
        Assert.Throws<ClaveNoEncontradaException>(() => Dijkstra.Calcular(GrafoCormen(), "w"));
    }

    [Fact]
    public void Calcular_GrafoNulo_LanzaArgumentNull()
    {
        Assert.Throws<ArgumentNullException>(() => Dijkstra.Calcular<string>(null!, "s"));
    }

    [Fact]
    public void Consultas_DestinoInexistente_LanzanClaveNoEncontrada()
    {
        ResultadoDijkstra<string> r = Dijkstra.Calcular(GrafoCormen(), "s");

        Assert.Throws<ClaveNoEncontradaException>(() => r.DistanciaA("w"));
        Assert.Throws<ClaveNoEncontradaException>(() => r.ExisteCamino("w"));
        Assert.Throws<ClaveNoEncontradaException>(() => r.CaminoHacia("w"));
    }

    [Fact]
    public void Consultas_VerticeAgregadoDespuesDelCalculo_LanzanClaveNoEncontrada()
    {
        GrafoPonderado<string> g = GrafoCormen();
        ResultadoDijkstra<string> r = Dijkstra.Calcular(g, "s");
        g.AgregarVertice("nuevo");

        Assert.Throws<ClaveNoEncontradaException>(() => r.DistanciaA("nuevo"));
    }

    [Fact]
    public void Calcular_OrigenIgualADestino_CaminoDeUnVerticeYDistanciaCero()
    {
        ResultadoDijkstra<string> r = Dijkstra.Calcular(GrafoCormen(), "t");

        Assert.Equal(0, r.DistanciaA("t"));
        Assert.Equal(new[] { "t" }, r.CaminoHacia("t"));
        Assert.Empty(r.HojaDeRuta("t"));
        Assert.Equal("t", r.Origen);
    }

    [Fact]
    public void Calcular_UnSoloVertice_DistanciaCero()
    {
        var g = new GrafoPonderado<int>();
        g.AgregarVertice(1);

        ResultadoDijkstra<int> r = Dijkstra.Calcular(g, 1, registrarTraza: true);

        Assert.Equal(0, r.DistanciaA(1));
        Assert.Equal(new[] { 1 }, r.CaminoHacia(1));
        Assert.Single(r.Traza);
    }

    [Fact]
    public void Calcular_UnSoloVerticeConBucle_ElBucleNoCambiaNada()
    {
        var g = new GrafoPonderado<int>();
        g.AgregarVertice(1);
        g.AgregarArista(1, 1, 0);

        ResultadoDijkstra<int> r = Dijkstra.Calcular(g, 1);

        Assert.Equal(0, r.DistanciaA(1));
        Assert.Equal(new[] { 1 }, r.CaminoHacia(1));
    }

    [Fact]
    public void Calcular_AristasDePesoCero_DistanciaCeroYCaminoCompleto()
    {
        var g = new GrafoPonderado<string>();
        foreach (string v in new[] { "a", "b", "c", "d" })
        {
            g.AgregarVertice(v);
        }

        g.AgregarArista("a", "b", 0);
        g.AgregarArista("b", "c", 0);
        g.AgregarArista("a", "c", 1);
        g.AgregarArista("c", "d", 2);

        ResultadoDijkstra<string> r = Dijkstra.Calcular(g, "a");

        Assert.Equal(0, r.DistanciaA("c"));
        Assert.Equal(new[] { "a", "b", "c" }, r.CaminoHacia("c"));
        Assert.Equal(2, r.DistanciaA("d"));
        AssertCaminoValido(g, r, "d");
    }

    [Fact]
    public void Calcular_EmpateDeDistancias_CaminoDeCostoMinimoValido()
    {
        // Dos rutas de costo 10 de A a D: A-B-D (4+6) y A-C-D (7+3).
        var g = new GrafoPonderado<string>();
        foreach (string v in new[] { "A", "B", "C", "D" })
        {
            g.AgregarVertice(v);
        }

        g.AgregarArista("A", "B", 4);
        g.AgregarArista("B", "D", 6);
        g.AgregarArista("A", "C", 7);
        g.AgregarArista("C", "D", 3);

        ResultadoDijkstra<string> r = Dijkstra.Calcular(g, "A");

        Assert.Equal(10, r.DistanciaA("D"));
        AssertCaminoValido(g, r, "D"); // se verifica el costo, no cual de las dos rutas eligio
        Assert.Equal(3, r.CaminoHacia("D").Length);
    }

    [Fact]
    public void Calcular_CalleDobleSentido_ParaLaRedUrbana()
    {
        var g = new GrafoPonderado<string>();
        foreach (string v in new[] { "CEDIS", "Centro", "Norte", "Sur" })
        {
            g.AgregarVertice(v);
        }

        g.AgregarAristaBidireccional("CEDIS", "Centro", 4);
        g.AgregarAristaBidireccional("Centro", "Norte", 3);
        g.AgregarAristaBidireccional("CEDIS", "Sur", 2);
        g.AgregarArista("Sur", "Norte", 9); // un solo sentido

        ResultadoDijkstra<string> desdeNorte = Dijkstra.Calcular(g, "Norte");

        Assert.Equal(7, desdeNorte.DistanciaA("CEDIS")); // Norte -> Centro -> CEDIS
        Assert.Equal(9, desdeNorte.DistanciaA("Sur"));   // no puede usar Sur -> Norte al reves
    }

    // ---------------- Recursion profunda ----------------

    [Fact]
    public void CaminoHacia_CaminoLinealDe5000Vertices_SeReconstruyeCompleto()
    {
        const int n = 5_000;
        var g = new GrafoPonderado<int>();
        for (int i = 0; i < n; i++)
        {
            g.AgregarVertice(i);
        }

        for (int i = 0; i + 1 < n; i++)
        {
            g.AgregarArista(i, i + 1, 1);
        }

        ResultadoDijkstra<int> r = Dijkstra.Calcular(g, 0);
        int[] camino = r.CaminoHacia(n - 1); // 5,000 niveles de recursion

        Assert.Equal(n, camino.Length);
        for (int i = 0; i < n; i++)
        {
            Assert.Equal(i, camino[i]);
        }

        Assert.Equal(n - 1, r.DistanciaA(n - 1));
        Assert.Equal(n - 1, r.HojaDeRuta(n - 1).Length);
    }

    // ---------------- Propiedad: Dijkstra contra Floyd-Warshall ----------------

    /// <summary>Floyd-Warshall O(V^3) de referencia, escrito aqui para no depender del codigo bajo prueba.</summary>
    private static double[,] FloydWarshall(int n, (int Desde, int Hacia, int Peso)[] aristas)
    {
        var d = new double[n, n];
        for (int i = 0; i < n; i++)
        {
            for (int j = 0; j < n; j++)
            {
                d[i, j] = i == j ? 0 : double.PositiveInfinity;
            }
        }

        foreach ((int desde, int hacia, int peso) in aristas)
        {
            if (peso < d[desde, hacia])
            {
                d[desde, hacia] = peso;
            }
        }

        for (int k = 0; k < n; k++)
        {
            for (int i = 0; i < n; i++)
            {
                if (double.IsPositiveInfinity(d[i, k]))
                {
                    continue;
                }

                for (int j = 0; j < n; j++)
                {
                    double porK = d[i, k] + d[k, j];
                    if (porK < d[i, j])
                    {
                        d[i, j] = porK;
                    }
                }
            }
        }

        return d;
    }

    [Fact]
    public void Propiedad_50GrafosAleatorios_DistanciasIgualQueFloydWarshallYCaminosValidos()
    {
        var azar = new Random(SemillaFija);
        long destinosVerificados = 0;
        for (int caso = 0; caso < 50; caso++)
        {
            int n = azar.Next(1, 151);
            double densidad = azar.NextDouble() * 0.25; // de casi vacio (muchos inalcanzables) a denso
            var grafo = new GrafoPonderado<int>();
            for (int i = 0; i < n; i++)
            {
                grafo.AgregarVertice(i);
            }

            var aristas = new List<(int, int, int)>();
            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < n; j++)
                {
                    if (azar.NextDouble() < densidad)
                    {
                        int peso = azar.Next(0, 101); // enteros 0..100: sumas exactas en double
                        grafo.AgregarArista(i, j, peso);
                        aristas.Add((i, j, peso));
                    }
                }
            }

            double[,] referencia = FloydWarshall(n, aristas.ToArray());
            for (int origen = 0; origen < n; origen++)
            {
                ResultadoDijkstra<int> r = Dijkstra.Calcular(grafo, origen);
                for (int destino = 0; destino < n; destino++)
                {
                    double esperada = referencia[origen, destino];
                    Assert.True(
                        esperada.Equals(r.DistanciaA(destino)),
                        $"caso {caso} (n={n}): dist({origen},{destino}) = {r.DistanciaA(destino)}, Floyd-Warshall = {esperada}");
                    Assert.Equal(!double.IsPositiveInfinity(esperada), r.ExisteCamino(destino));
                    if (r.ExisteCamino(destino))
                    {
                        AssertCaminoValido(grafo, r, destino);
                    }

                    destinosVerificados++;
                }
            }
        }

        _salida.WriteLine($"Pares (origen, destino) verificados: {destinosVerificados}");
        Assert.True(destinosVerificados > 50);
    }
}
