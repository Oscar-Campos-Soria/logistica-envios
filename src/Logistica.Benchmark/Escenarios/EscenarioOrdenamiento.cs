using Logistica.Benchmark.Infraestructura;
using Logistica.Dominio.Entidades;
using Logistica.Estructuras.Ordenamiento;
using Logistica.Servicios.Comun;
using Logistica.Servicios.Lotes;
using Logistica.Servicios.Simulacion;

namespace Logistica.Benchmark.Escenarios;

/// <summary>
/// Ordenamiento: QuickSort, MergeSort, HeapSort, InsercionSort (linea base cuadratica) y Array.Sort (referencia del
/// framework) sobre <see cref="Paquete"/>[] y sobre int[], con los patrones aleatorio, ordenado, inverso y urgencia
/// (solo 2 valores distintos).
/// </summary>
/// <remarks>
/// <para>Paquetes: los patrones aleatorio, ordenado e inverso ordenan por PESO; el patron urgencia ordena por URGENCIA
/// (Express/Estandar). Enteros: aleatorio, 0..n-1, n..1 y valores 0/1.</para>
/// <para>Teorico: n log2 n para los O(n log n) y Array.Sort. Para la insercion, las comparaciones ESPERADAS de cada
/// patron: n^2/4 aleatorio, n^2/2 inverso, n - 1 ordenado y n^2/8 con 2 valores (inversiones esperadas).</para>
/// <para>La insercion solo se mide hasta <see cref="OpcionesBenchmark.LimiteCuadratico"/>; por encima se escribe una fila
/// "omitido: O(n^2)" con la estimacion extrapolada c·n^2 (c ajustado en el ultimo n medido). Con datos ya ordenados la
/// insercion es O(n), asi que en ese patron si se mide en todos los tamanos.</para>
/// </remarks>
public sealed class EscenarioOrdenamiento
{
    /// <summary>Nombre del archivo CSV.</summary>
    public const string Archivo = "ordenamiento.csv";

    /// <summary>Columnas propias del escenario.</summary>
    public static readonly string[] ColumnasExtra = { "tipo_dato", "estado", "estimacion_ms" };

    private static readonly string[] Patrones = { "aleatorio", "ordenado", "inverso", "urgencia" };

    private readonly ContextoBanco _contexto;
    private readonly TablaCsv _tabla = new(ColumnasExtra);

    /// <summary>Crea el escenario.</summary>
    /// <param name="contexto">Contexto de la corrida.</param>
    public EscenarioOrdenamiento(ContextoBanco contexto)
    {
        _contexto = contexto;
    }

    /// <summary>Ejecuta todas las mediciones y escribe el CSV.</summary>
    public void Ejecutar()
    {
        _contexto.Progreso.WriteLine("== Ordenamiento ==");
        foreach (string patron in Patrones)
        {
            var seriePaquete = new SerieOrden("Paquete", patron, new ReferenciaInsercion());
            var serieEntero = new SerieOrden("int", patron, new ReferenciaInsercion());
            foreach (int n in _contexto.Opciones.Tamanos)
            {
                var generador = new GeneradorDatos(_contexto.Opciones.Semilla + n, RelojSistema.Instancia);
                (Paquete[] paquetes, IComparer<Paquete> criterio) = DatosPaquete(generador, patron, n);
                MedirTodos(seriePaquete, paquetes, criterio);
                MedirTodos(serieEntero, DatosEnteros(patron, n, _contexto.Opciones.Semilla + n), Comparer<int>.Default);
            }
        }

        _tabla.Guardar(_contexto.Ruta(Archivo));
    }

    private void MedirTodos<T>(SerieOrden serie, T[] datos, IComparer<T> criterio)
    {
        var algoritmos = new (string Nombre, Action<T[], IComparer<T>> Ordenar)[]
        {
            ("QuickSort", (a, c) => QuickSort.Ordenar(a, a.Length, c)),
            ("MergeSort", (a, c) => MergeSort.Ordenar(a, a.Length, c)),
            ("HeapSort", (a, c) => HeapSort.Ordenar(a, a.Length, c)),
            ("InsercionSort", (a, c) => InsercionSort.Ordenar(a, 0, a.Length - 1, c)),
            ("Array.Sort", (a, c) => Array.Sort(a, c)), // referencia del framework (solo para comparar)
        };

        foreach ((string Nombre, Action<T[], IComparer<T>> Ordenar) algoritmo in algoritmos)
        {
            MedirAlgoritmo(serie, algoritmo, datos, criterio);
        }
    }

    private void MedirAlgoritmo<T>(SerieOrden serie, (string Nombre, Action<T[], IComparer<T>> Ordenar) algoritmo, T[] datos, IComparer<T> criterio)
    {
        (string nombre, Action<T[], IComparer<T>> ordenar) = algoritmo;
        int n = datos.Length;
        bool esInsercion = nombre == "InsercionSort";
        double teorico = esInsercion ? TeoricoInsercion(serie.Patron, n) : n * Math.Log2(n);
        string caso = $"{nombre} {serie.Tipo} {serie.Patron} n={n}";
        if (esInsercion && serie.Patron != "ordenado" && n > _contexto.Opciones.LimiteCuadratico)
        {
            double estimacion = serie.Insercion.EstimarMs(n);
            _tabla.Agregar("ordenamiento", nombre, serie.Patron, n, 0, null, null, null, null, null, null, teorico, null, serie.Tipo, "omitido: O(n^2)", estimacion);
            _contexto.InformarOmitido("orden", caso, $"O(n^2), estimado {estimacion:0} ms");
            return;
        }

        var contador = new ComparadorContador<T>(criterio);
        var trabajo = new T[n];
        Medicion m = Medidor.Medir(
            esInsercion ? _contexto.RepeticionesCuadraticas : _contexto.Opciones.Repeticiones,
            preparar: () => Array.Copy(datos, trabajo, n),
            ejecutar: () => ordenar(trabajo, contador),
            calentar: () =>
            {
                contador.IniciarConteo(); // el calentamiento cuenta comparaciones; las corridas medidas no
                ordenar(trabajo, contador);
                contador.Activo = false;
            });
        if (esInsercion)
        {
            serie.Insercion.Registrar(n, m.MedianaMs);
        }

        _tabla.Agregar(
            "ordenamiento", nombre, serie.Patron, n, m.Repeticiones, m.MedianaMs, m.MinimoMs, m.MaximoMs, m.DesviacionMs, m.CpuMedianaMs,
            contador.Comparaciones, teorico, contador.Comparaciones / teorico, serie.Tipo, "medido", null);
        _contexto.Informar("orden", caso, m);
    }

    private static double TeoricoInsercion(string patron, int n) => patron switch
    {
        "ordenado" => n - 1,
        "inverso" => (double)n * n / 2,
        "urgencia" => (double)n * n / 8,
        _ => (double)n * n / 4,
    };

    private static (Paquete[] Datos, IComparer<Paquete> Criterio) DatosPaquete(GeneradorDatos generador, string patron, int n)
    {
        Paquete[] lote = generador.GenerarLote(n);
        switch (patron)
        {
            case "ordenado":
                MergeSort.Ordenar(lote, n, ComparadoresPaquete.PorPeso);
                return (lote, ComparadoresPaquete.PorPeso);
            case "inverso":
                MergeSort.Ordenar(lote, n, new ComparadorInverso<Paquete>(ComparadoresPaquete.PorPeso));
                return (lote, ComparadoresPaquete.PorPeso);
            case "urgencia":
                return (lote, ComparadoresPaquete.PorUrgencia);
            default:
                return (lote, ComparadoresPaquete.PorPeso);
        }
    }

    private static int[] DatosEnteros(string patron, int n, int semilla)
    {
        var azar = new Random(semilla);
        var datos = new int[n];
        for (int i = 0; i < n; i++)
        {
            datos[i] = patron switch
            {
                "ordenado" => i,
                "inverso" => n - i,
                "urgencia" => azar.Next(2),
                _ => azar.Next(),
            };
        }

        return datos;
    }

    /// <summary>Tipo de dato y patron de una serie de tamanos, con la ultima medicion de insercion para estimar las omitidas.</summary>
    private sealed record SerieOrden(string Tipo, string Patron, ReferenciaInsercion Insercion);

    /// <summary>Ultimo tiempo medido de InsercionSort; extrapola como n^2 los tamanos que ya no se miden.</summary>
    private sealed class ReferenciaInsercion
    {
        private double _ultimaMs;
        private int _ultimoN;

        public void Registrar(int n, double medianaMs)
        {
            _ultimoN = n;
            _ultimaMs = medianaMs;
        }

        public double EstimarMs(int n) => _ultimaMs / ((double)_ultimoN * _ultimoN) * n * n;
    }
}
