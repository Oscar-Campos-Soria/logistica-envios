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

            var cmpMonticulo = new ComparadorContador<int>(Comparer<int>.Default);
            Registrar("Monticulo", n, n * Math.Log2(n), cmpMonticulo, _contexto.Opciones.Repeticiones, () =>
            {
                var cola = new ColaPrioridad<int, int>(cmpMonticulo);
                for (int i = 0; i < n; i++)
                {
                    cola.Encolar(i, prioridades[i]);
                }

                while (cola.IntentarDesencolar(out int e, out _))
                {
                    _suma += e;
                }
            });

            if (n > _contexto.Opciones.LimiteCuadratico)
            {
                _tabla.Agregar("cola_prioridad", "ListaOrdenada", "aleatorio", n, 0, null, null, null, null, null, null, (double)n * n / 2, null, 2 * n, "omitido: O(n^2)");
                _contexto.InformarOmitido("cola", $"ListaOrdenada n={n}", "insercion O(n) por elemento");
                continue;
            }

            var cmpLista = new ComparadorContador<int>(Comparer<int>.Default);
            Registrar("ListaOrdenada", n, (double)n * n / 2, cmpLista, _contexto.RepeticionesCuadraticas, () =>
            {
                var cola = new ColaPrioridadListaOrdenada<int, int>(cmpLista);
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

        _tabla.Guardar(_contexto.Ruta(Archivo));
        GC.KeepAlive(_suma);
    }

    private void Registrar(string algoritmo, int n, double teorico, ComparadorContador<int> contador, int repeticiones, Action ejecutar)
    {
        Medicion m = Medidor.Medir(repeticiones, () => { }, ejecutar, () =>
        {
            contador.IniciarConteo();
            ejecutar();
            contador.Activo = false;
        });
        _tabla.Agregar(
            "cola_prioridad", algoritmo, "aleatorio", n, m.Repeticiones, m.MedianaMs, m.MinimoMs, m.MaximoMs, m.DesviacionMs, m.CpuMedianaMs,
            contador.Comparaciones, teorico, contador.Comparaciones / teorico, 2 * n, "medido");
        _contexto.Informar("cola", $"{algoritmo} n={n}", m);
    }
}
