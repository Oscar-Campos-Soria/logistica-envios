using Logistica.Benchmark;
using Logistica.Benchmark.Escenarios;
using Logistica.Benchmark.Infraestructura;
using Logistica.Benchmark.LineasBase;
using Logistica.Estructuras.NoLineales.Grafos;
using Logistica.Estructuras.NoLineales.Grafos.Algoritmos;

namespace Logistica.Tests.Benchmark;

public class EstadisticaTests
{
    [Fact]
    public void Mediana_NumeroImparDeDatos_ElCentral()
    {
        Assert.Equal(2.0, Estadistica.Mediana(new[] { 3.0, 1.0, 2.0 }));
        Assert.Equal(7.0, Estadistica.Mediana(new[] { 7.0 }));
    }

    [Fact]
    public void Mediana_NumeroParDeDatos_PromedioDeLosDosCentrales()
    {
        Assert.Equal(2.5, Estadistica.Mediana(new[] { 4.0, 1.0, 3.0, 2.0 }));
        Assert.Equal(15.0, Estadistica.Mediana(new[] { 10.0, 20.0 }));
    }

    [Fact]
    public void Mediana_NoModificaLaSerie_YEsRobustaAUnValorExtremo()
    {
        double[] serie = { 5.0, 1.0, 1000.0, 3.0, 4.0 };

        Assert.Equal(4.0, Estadistica.Mediana(serie));
        Assert.Equal(new[] { 5.0, 1.0, 1000.0, 3.0, 4.0 }, serie);
    }

    [Fact]
    public void DesviacionEstandar_Muestral_ConDatosConocidos()
    {
        // Media 5; suma de cuadrados 32; muestral = sqrt(32 / 7) = 2.13809...
        double[] serie = { 2, 4, 4, 4, 5, 5, 7, 9 };

        Assert.Equal(Math.Sqrt(32.0 / 7.0), Estadistica.DesviacionEstandar(serie), 12);
        Assert.Equal(5.0, Estadistica.Media(serie));
        Assert.Equal(0.0, Estadistica.DesviacionEstandar(new[] { 3.0 }));
        Assert.Equal(0.0, Estadistica.DesviacionEstandar(new[] { 3.0, 3.0, 3.0 }));
    }

    [Fact]
    public void MinimoMaximoYMedicion()
    {
        Medicion m = Medicion.Desde(new[] { 3.0, 1.0, 2.0 }, new[] { 30.0, 10.0, 20.0 });

        Assert.Equal(new Medicion(3, 2.0, 1.0, 3.0, 1.0, 20.0), m);
    }

    [Fact]
    public void SerieVacia_LanzaArgumentException()
    {
        Assert.Throws<ArgumentException>(() => Estadistica.Mediana(Array.Empty<double>()));
        Assert.Throws<ArgumentException>(() => Estadistica.DesviacionEstandar(Array.Empty<double>()));
    }

    [Fact]
    public void Medidor_PreparaFueraDeLoMedido_YCalientaUnaVez()
    {
        int preparaciones = 0;
        int ejecuciones = 0;
        int calentamientos = 0;

        Medicion m = Medidor.Medir(5, () => preparaciones++, () => ejecuciones++, () => calentamientos++);

        Assert.Equal(5, m.Repeticiones);
        Assert.Equal(6, preparaciones); // 1 para el calentamiento + 1 antes de cada repeticion
        Assert.Equal(5, ejecuciones);
        Assert.Equal(1, calentamientos);
        Assert.Throws<ArgumentOutOfRangeException>(() => Medidor.Medir(0, () => { }, () => { }));
    }

    [Fact]
    public void ComparadorContador_SoloCuentaMientrasEstaActivo()
    {
        var contador = new ComparadorContador<int>(Comparer<int>.Default);
        contador.Compare(1, 2);
        Assert.Equal(0, contador.Comparaciones);

        contador.IniciarConteo();
        contador.Compare(1, 2);
        contador.Equals(1, 1);
        contador.Activo = false;
        contador.Compare(1, 2);

        Assert.Equal(2, contador.Comparaciones);
    }
}

public class BenchmarkPiezasTests
{
    [Fact]
    public void Opciones_PorDefectoYPersonalizadas()
    {
        Assert.True(OpcionesBenchmark.IntentarLeer(Array.Empty<string>(), out OpcionesBenchmark porDefecto, out _));
        Assert.Equal(new OpcionesBenchmark("todos", 7, false, OpcionesBenchmark.SemillaPorDefecto, null), porDefecto);
        Assert.Equal(new[] { 10_000, 50_000, 100_000 }, porDefecto.Tamanos);
        Assert.Equal(50_000, porDefecto.LimiteCuadratico);

        Assert.True(OpcionesBenchmark.IntentarLeer(new[] { "--escenario", "cola", "--repeticiones", "3", "--rapido", "--semilla", "5", "--salida", "x" }, out OpcionesBenchmark o, out _));
        Assert.Equal(new OpcionesBenchmark("cola", 3, true, 5, "x"), o);
        Assert.True(o.Incluye("cola"));
        Assert.False(o.Incluye("dijkstra"));
        Assert.Equal(2_000, o.LimiteCuadratico);
    }

    [Theory]
    [InlineData("--escenario", "otro")]
    [InlineData("--repeticiones", "0")]
    [InlineData("--repeticiones")]
    [InlineData("--semilla", "x")]
    [InlineData("--desconocido")]
    public void Opciones_Invalidas(params string[] args)
    {
        Assert.False(OpcionesBenchmark.IntentarLeer(args, out _, out string error));
        Assert.NotEmpty(error);
    }

    [Fact]
    public void ListaOrdenada_SaleEnOrdenYEsEstable()
    {
        var lista = new ColaPrioridadListaOrdenada<string, int>(Comparer<int>.Default);
        lista.Encolar("c", 3);
        lista.Encolar("a1", 1);
        lista.Encolar("b", 2);
        lista.Encolar("a2", 1);

        Assert.Equal(new[] { "a1", "a2", "b", "c" }, new[] { lista.Desencolar(), lista.Desencolar(), lista.Desencolar(), lista.Desencolar() });
        Assert.Throws<Logistica.Estructuras.Excepciones.EstructuraVaciaException>(() => lista.Desencolar());
    }

    [Fact]
    public void GrafoDelBanco_EsConexoYTiene4VAristas()
    {
        GrafoPonderado<int> grafo = EscenarioDijkstra.CrearGrafo(500, 7);

        Assert.Equal(2_000, grafo.CantidadAristas);
        ResultadoDijkstra<int> r = Dijkstra.Calcular(grafo, 0);
        for (int v = 0; v < 500; v++)
        {
            Assert.True(r.ExisteCamino(v));
        }
    }

    [Fact]
    public void TablaCsv_FormatoInvarianteYCeldasVacias()
    {
        var tabla = new TablaCsv("extra");
        tabla.Agregar("e", "a", "p", 10, 1, 1.5, 1.0, 2.0, 0.25, 1.25, null, 33.2192809, double.NaN, "x,y");

        Assert.Equal("escenario,algoritmo,patron,n,repeticiones,mediana_ms,min_ms,max_ms,desv_ms,cpu_mediana_ms,comparaciones,teorico,razon_empirica_teorica,extra", tabla.Encabezado);
        Assert.Throws<ArgumentException>(() => tabla.Agregar("solo uno"));
        string ruta = Path.Combine(Path.GetTempPath(), $"tabla-{Guid.NewGuid():N}.csv");
        tabla.Guardar(ruta);
        Assert.Equal("e,a,p,10,1,1.5,1,2,0.25,1.25,,33.219281,,\"x,y\"", File.ReadAllLines(ruta)[1]);
        File.Delete(ruta);
    }
}

/// <summary>Corrida real del banco en modo rapido, en un directorio temporal.</summary>
public class BancoRapidoTests
{
    private static readonly (string Archivo, string Encabezado)[] Esperados =
    {
        ("ordenamiento.csv", "escenario,algoritmo,patron,n,repeticiones,mediana_ms,min_ms,max_ms,desv_ms,cpu_mediana_ms,comparaciones,teorico,razon_empirica_teorica,tipo_dato,estado,estimacion_ms"),
        ("busqueda.csv", "escenario,algoritmo,patron,n,repeticiones,mediana_ms,min_ms,max_ms,desv_ms,cpu_mediana_ms,comparaciones,teorico,razon_empirica_teorica,consultas,ns_por_busqueda,construccion_ms,altura,factor_carga,cadena_maxima,estado"),
        ("cola_prioridad.csv", "escenario,algoritmo,patron,n,repeticiones,mediana_ms,min_ms,max_ms,desv_ms,cpu_mediana_ms,comparaciones,teorico,razon_empirica_teorica,operaciones,estado"),
        ("dijkstra.csv", "escenario,algoritmo,patron,n,repeticiones,mediana_ms,min_ms,max_ms,desv_ms,cpu_mediana_ms,comparaciones,teorico,razon_empirica_teorica,vertices,aristas,construccion_ms"),
    };

    [Fact]
    public void Rapido_GeneraLosCuatroCsvConEncabezadosExactosYEntorno()
    {
        string directorio = Path.Combine(Path.GetTempPath(), $"banco-{Guid.NewGuid():N}");
        var consola = new StringWriter();
        try
        {
            int codigo = Banco.Ejecutar(new[] { "--rapido", "--repeticiones", "2", "--salida", directorio }, consola);

            Assert.Equal(0, codigo);
            foreach ((string archivo, string encabezado) in Esperados)
            {
                string[] lineas = File.ReadAllLines(Path.Combine(directorio, archivo));
                Assert.Equal(encabezado, lineas[0]);
                Assert.True(lineas.Length > 2, $"{archivo} casi sin filas");
                int columnas = encabezado.Split(',').Length;
                for (int i = 1; i < lineas.Length; i++)
                {
                    Assert.False(string.IsNullOrWhiteSpace(lineas[i]), $"{archivo}: fila {i} vacia");
                    Assert.Equal(columnas, lineas[i].Split(',').Length);
                }
            }

            string entorno = File.ReadAllText(Path.Combine(directorio, "entorno.txt"));
            foreach (string clave in new[] { "cpu:", "nucleos_logicos:", "ram:", "so:", "dotnet:", "configuracion:", "semilla:", "fecha_inicio:", "duracion_total_s:" })
            {
                Assert.Contains(clave, entorno);
            }

            string[] orden = File.ReadAllLines(Path.Combine(directorio, "ordenamiento.csv"));
            Assert.Contains(orden, l => l.Contains("InsercionSort,aleatorio,5000,0,", StringComparison.Ordinal) && l.Contains("omitido: O(n^2)", StringComparison.Ordinal));
            Assert.Contains(orden, l => l.StartsWith("ordenamiento,InsercionSort,ordenado,5000,2,", StringComparison.Ordinal)); // O(n): si se mide
            Assert.Contains("Listo en", consola.ToString());
        }
        finally
        {
            if (Directory.Exists(directorio))
            {
                Directory.Delete(directorio, recursive: true);
            }
        }
    }

    [Fact]
    public void ArgumentosInvalidos_Codigo2()
    {
        var consola = new StringWriter();

        Assert.Equal(2, Banco.Ejecutar(new[] { "--escenario", "nada" }, consola));
        Assert.Contains(OpcionesBenchmark.Uso, consola.ToString());
    }
}
