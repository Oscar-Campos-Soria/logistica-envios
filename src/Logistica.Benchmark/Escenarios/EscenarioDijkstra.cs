using Logistica.Benchmark.Infraestructura;
using Logistica.Estructuras.NoLineales.Grafos;
using Logistica.Estructuras.NoLineales.Grafos.Algoritmos;

namespace Logistica.Benchmark.Escenarios;

/// <summary>
/// Dijkstra sobre grafos aleatorios CONEXOS con V vertices y E aproximadamente 4V aristas dirigidas, pesos enteros de 1
/// a 100. Se garantiza la conexidad con un arbol aleatorio de calles de doble sentido (cada vertice v se une con un
/// vertice anterior al azar) y se completan aristas dirigidas aleatorias sin repetir hasta llegar a 4V.
/// Teorico: (V + E) log2 V. Como Dijkstra no recibe comparador, la razon empirica/teorica se reporta en
/// nanosegundos por unidad teorica (mediana_ns / teorico): debe ser casi constante si el costo es O((V + E) log V).
/// </summary>
public sealed class EscenarioDijkstra
{
    /// <summary>Nombre del archivo CSV.</summary>
    public const string Archivo = "dijkstra.csv";

    /// <summary>Columnas propias del escenario.</summary>
    public static readonly string[] ColumnasExtra = { "vertices", "aristas", "construccion_ms" };

    private readonly ContextoBanco _contexto;
    private readonly TablaCsv _tabla = new(ColumnasExtra);
    private double _suma;

    /// <summary>Crea el escenario.</summary>
    /// <param name="contexto">Contexto de la corrida.</param>
    public EscenarioDijkstra(ContextoBanco contexto)
    {
        _contexto = contexto;
    }

    /// <summary>Ejecuta todas las mediciones y escribe el CSV.</summary>
    public void Ejecutar()
    {
        _contexto.Progreso.WriteLine("== Dijkstra ==");
        foreach (int v in _contexto.Opciones.Vertices)
        {
            long inicio = System.Diagnostics.Stopwatch.GetTimestamp();
            GrafoPonderado<int> grafo = CrearGrafo(v, _contexto.Opciones.Semilla + v);
            double construccion = System.Diagnostics.Stopwatch.GetElapsedTime(inicio).TotalMilliseconds;
            int e = grafo.CantidadAristas;
            double teorico = (v + e) * Math.Log2(v);

            Medicion m = Medidor.Medir(_contexto.Opciones.Repeticiones, () => { }, () => _suma += Dijkstra.Calcular(grafo, 0).DistanciaA(v - 1));
            _tabla.Agregar(
                "dijkstra", "Dijkstra+Monticulo", "aleatorio_conexo", v, m.Repeticiones, m.MedianaMs, m.MinimoMs, m.MaximoMs, m.DesviacionMs, m.CpuMedianaMs,
                null, teorico, m.MedianaMs * 1e6 / teorico, v, e, construccion);
            _contexto.Informar("dijk", $"V={v} E={e}", m);
        }

        _tabla.Guardar(_contexto.Ruta(Archivo));
        GC.KeepAlive(_suma);
    }

    /// <summary>Grafo conexo aleatorio con unas 4V aristas dirigidas.</summary>
    /// <param name="v">Vertices.</param>
    /// <param name="semilla">Semilla.</param>
    /// <returns>El grafo.</returns>
    public static GrafoPonderado<int> CrearGrafo(int v, int semilla)
    {
        var azar = new Random(semilla);
        var grafo = new GrafoPonderado<int>();
        for (int i = 0; i < v; i++)
        {
            grafo.AgregarVertice(i);
        }

        for (int i = 1; i < v; i++)
        {
            grafo.AgregarAristaBidireccional(azar.Next(i), i, azar.Next(1, 101)); // arbol: conexo
        }

        int objetivo = 4 * v;
        while (grafo.CantidadAristas < objetivo)
        {
            int origen = azar.Next(v);
            int destino = azar.Next(v);
            if (origen != destino && !grafo.ExisteArista(origen, destino))
            {
                grafo.AgregarArista(origen, destino, azar.Next(1, 101));
            }
        }

        return grafo;
    }
}
