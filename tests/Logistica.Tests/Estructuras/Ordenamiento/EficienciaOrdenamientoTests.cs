using Logistica.Estructuras.Ordenamiento;
using Xunit.Abstractions;

namespace Logistica.Tests.Estructuras.Ordenamiento;

/// <summary>
/// Eficiencia medida por NUMERO DE COMPARACIONES (determinista), no por cronometro (inestable en CI).
/// Los conteos se imprimen con <see cref="ITestOutputHelper"/> para el reporte.
/// </summary>
public class EficienciaOrdenamientoTests
{
    private const int N = 100_000;
    private readonly ITestOutputHelper _salida;

    public EficienciaOrdenamientoTests(ITestOutputHelper salida)
    {
        _salida = salida;
    }

    private static readonly double CotaQuickSort = 3 * ComparadorContador<int>.NLogN(N); // 3 n log2 n

    public static TheoryData<string> PatronesExigidos => new() { "tresValores", "ordenado", "inverso" };

    public static TheoryData<string> TodosLosPatrones => new() { "aleatorio", "ordenado", "inverso", "iguales", "tresValores", "organo" };

    private static long Contar(Action<int[], IComparer<int>> ordenar, string patron)
    {
        int[] datos = OrdenamientoContratoTests.GenerarPatron(patron, N);
        var contador = new ComparadorContador<int>(Comparer<int>.Default, limite: (long)(20 * ComparadorContador<int>.NLogN(N)));
        ordenar(datos, contador);
        for (int i = 1; i < datos.Length; i++)
        {
            Assert.True(datos[i - 1] <= datos[i]);
        }

        return contador.Comparaciones;
    }

    [Theory]
    [MemberData(nameof(PatronesExigidos))]
    public void QuickSort_100000Elementos_MenosDe3NLog2NComparaciones(string patron)
    {
        long comparaciones = Contar((d, c) => QuickSort.Ordenar(d, d.Length, c), patron);

        _salida.WriteLine($"QuickSort {patron}: {comparaciones:N0} comparaciones (cota 3 n log2 n = {CotaQuickSort:N0}; {comparaciones / ComparadorContador<int>.NLogN(N):F3} n log2 n)");
        Assert.True(comparaciones < CotaQuickSort, $"{comparaciones:N0} >= {CotaQuickSort:N0}: QuickSort se degrado con '{patron}'");
    }

    [Fact]
    public void QuickSort_TresValoresDistintos_CasiLineal()
    {
        // Con k valores distintos la particion de 3 vias cuesta O(n log k): aqui ~ unas pocas n, no n log n.
        long comparaciones = Contar((d, c) => QuickSort.Ordenar(d, d.Length, c), "tresValores");

        Assert.True(comparaciones < 4L * N, $"{comparaciones:N0} comparaciones; se esperaban menos de 4n = {4L * N:N0}");
    }

    [Fact]
    public void TablaDeComparaciones_ParaElReporte()
    {
        // No es una prueba de rendimiento estricta: imprime la tabla y solo exige la cota general 3 n log2 n.
        _salida.WriteLine($"Comparaciones con n = {N:N0} (n log2 n = {ComparadorContador<int>.NLogN(N):N0})");
        _salida.WriteLine($"{"Patron",-12} | {"QuickSort",12} | {"MergeSort",12} | {"HeapSort",12}");
        _salida.WriteLine(new string('-', 58));
        foreach (string patron in new[] { "aleatorio", "ordenado", "inverso", "iguales", "tresValores", "organo" })
        {
            long q = Contar((d, c) => QuickSort.Ordenar(d, d.Length, c), patron);
            long m = Contar((d, c) => MergeSort.Ordenar(d, d.Length, c), patron);
            long h = Contar((d, c) => HeapSort.Ordenar(d, d.Length, c), patron);
            _salida.WriteLine($"{patron,-12} | {q,12:N0} | {m,12:N0} | {h,12:N0}");
            Assert.True(m < CotaQuickSort && h < CotaQuickSort, $"MergeSort o HeapSort supero 3 n log2 n con '{patron}'");

            // "organo" es el caso desfavorable conocido de la mediana de tres (no cuadratico, pero ~3.6 n log2 n
            // con n = 100,000); se le exige una cota mas holgada y queda documentado en QuickSort.
            double cotaQuick = patron == "organo" ? 5 * ComparadorContador<int>.NLogN(N) : CotaQuickSort;
            Assert.True(q < cotaQuick, $"QuickSort {q:N0} >= {cotaQuick:N0} con '{patron}'");
        }
    }

    [Fact]
    public void MergeSort_DatosYaOrdenados_LinealPorOmisionDeMezcla()
    {
        long comparaciones = Contar((d, c) => MergeSort.Ordenar(d, d.Length, c), "ordenado");

        // Solo la insercion en bloques de <= 16 (15 comparaciones por bloque) y 1 comparacion por mezcla omitida.
        Assert.True(comparaciones < 2L * N, $"{comparaciones:N0} comparaciones; se esperaban menos de 2n");
    }
}
