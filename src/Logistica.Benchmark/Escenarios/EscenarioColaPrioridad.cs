using Logistica.Benchmark.Infraestructura;
using Logistica.Benchmark.LineasBase;
using Logistica.Estructuras.NoLineales;

namespace Logistica.Benchmark.Escenarios;

/// <summary>
/// Cola de prioridad: encolar n elementos con prioridades aleatorias y desencolarlos todos, con el MONTICULO binario
/// (<see cref="ColaPrioridad{TElemento, TPrioridad}"/>) contra la linea base de LISTA ENLAZADA ORDENADA (insercion O(n)).
/// Teorico: n log2 n (monticulo) contra n^2/2 (lista, peor caso de las comparaciones al insertar).
/// </summary>
public sealed class EscenarioColaPrioridad
{
    /// <summary>Nombre del archivo CSV.</summary>
    public const string Archivo = "cola_prioridad.csv";

    /// <summary>Columnas propias del escenario.</summary>
    public static readonly string[] ColumnasExtra = { "operaciones", "estado" };

    private readonly ContextoBanco _contexto;
    private readonly TablaCsv _tabla = new(ColumnasExtra);
    private long _suma;

    /// <summary>Crea el escenario.</summary>
    /// <param name="contexto">Contexto de la corrida.</param>
    public EscenarioColaPrioridad(ContextoBanco contexto)
    {
        _contexto = contexto;
    }

    /// <summary>Ejecuta todas las mediciones y escribe el CSV.</summary>
    public void Ejecutar()
    {
        _contexto.Progreso.WriteLine("== Cola de prioridad ==");
        foreach (int n in _contexto.Opciones.Tamanos)
        {
            var azar = new Random(_contexto.Opciones.Semilla + n);
            var prioridades = new int[n];
            for (int i = 0; i < n; i++)
            {
                prioridades[i] = azar.Next();
            }

            MedirMonticulo(prioridades);
            if (n > _contexto.Opciones.LimiteCuadratico)
            {
                _tabla.Agregar("cola_prioridad", "ListaOrdenada", "aleatorio", n, 0, null, null, null, null, null, null, (double)n * n / 2, null, 2 * n, "omitido: O(n^2)");
                _contexto.InformarOmitido("cola", $"ListaOrdenada n={n}", "insercion O(n) por elemento");
                continue;
            }

            MedirListaOrdenada(prioridades);
        }

        _tabla.Guardar(_contexto.Ruta(Archivo));
        GC.KeepAlive(_suma);
    }

    private void MedirMonticulo(int[] prioridades)
    {
        int n = prioridades.Length;
        var contador = new ComparadorContador<int>(Comparer<int>.Default);
        Registrar(new CasoCola("Monticulo", n, n * Math.Log2(n), _contexto.Opciones.Repeticiones), contador, () =>
        {
            var cola = new ColaPrioridad<int, int>(contador);
            for (int i = 0; i < n; i++)
            {
                cola.Encolar(i, prioridades[i]);
            }

            while (cola.IntentarDesencolar(out int e, out _))
            {
                _suma += e;
            }
        });
    }

    private void MedirListaOrdenada(int[] prioridades)
    {
        int n = prioridades.Length;
        var contador = new ComparadorContador<int>(Comparer<int>.Default);
        Registrar(new CasoCola("ListaOrdenada", n, (double)n * n / 2, _contexto.RepeticionesCuadraticas), contador, () =>
        {
            var cola = new ColaPrioridadListaOrdenada<int, int>(contador);
            for (int i = 0; i < n; i++)
            {
                cola.Encolar(i, prioridades[i]);
            }

            while (cola.Contar > 0)
            {
                _suma += cola.Desencolar();
            }
        });
    }

    private void Registrar(CasoCola caso, ComparadorContador<int> contador, Action ejecutar)
    {
        Medicion m = Medidor.Medir(caso.Repeticiones, () => { }, ejecutar, () =>
        {
            contador.IniciarConteo();
            ejecutar();
            contador.Activo = false;
        });
        _tabla.Agregar(
            "cola_prioridad", caso.Algoritmo, "aleatorio", caso.N, m.Repeticiones, m.MedianaMs, m.MinimoMs, m.MaximoMs, m.DesviacionMs, m.CpuMedianaMs,
            contador.Comparaciones, caso.Teorico, contador.Comparaciones / caso.Teorico, 2 * caso.N, "medido");
        _contexto.Informar("cola", $"{caso.Algoritmo} n={caso.N}", m);
    }

    /// <summary>Algoritmo medido, tamano, comparaciones teoricas y repeticiones.</summary>
    private readonly record struct CasoCola(string Algoritmo, int N, double Teorico, int Repeticiones);
}
