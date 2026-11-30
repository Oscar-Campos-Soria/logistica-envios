using Logistica.Estructuras.Ordenamiento;

namespace Logistica.Tests.Estructuras.Ordenamiento;

/// <summary>
/// Contrato comun de los ordenamientos O(n log n). xUnit ejecuta cada prueba una vez por clase derivada
/// (QuickSort, MergeSort y HeapSort). El oraculo es <see cref="Array.Sort{T}(T[])"/> (permitido en pruebas).
/// </summary>
public abstract class OrdenamientoContratoTests
{
    private const int SemillaFija = 20261129;

    /// <summary>Llama al algoritmo bajo prueba.</summary>
    protected abstract void Ordenar<T>(T[] datos, int contar, IComparer<T>? comparador);

    /// <summary>
    /// Ordena con un comparador contador de limite generoso (20 n log n): ningun algoritmo correcto se acerca,
    /// pero una version degradada a O(n^2) falla rapido en vez de colgar la suite.
    /// </summary>
    private void OrdenarConLimite<T>(T[] datos, int contar, IComparer<T> comparador)
    {
        var contador = new ComparadorContador<T>(comparador, (long)(20 * ComparadorContador<T>.NLogN(contar)) + 1_000);
        Ordenar(datos, contar, contador);
    }

    public static TheoryData<int> Tamanos => new() { 0, 1, 2, 3, 15, 16, 17, 1_000, 100_000 };

    public static TheoryData<string, int> PatronesYTamanos
    {
        get
        {
            var datos = new TheoryData<string, int>();
            foreach (string patron in new[] { "ordenado", "inverso", "iguales", "tresValores", "organo", "dosValores" })
            {
                foreach (int n in new[] { 17, 1_000, 100_000 })
                {
                    datos.Add(patron, n);
                }
            }

            return datos;
        }
    }

    public static int[] GenerarPatron(string patron, int n)
    {
        var azar = new Random(SemillaFija);
        var datos = new int[n];
        for (int i = 0; i < n; i++)
        {
            datos[i] = patron switch
            {
                "ordenado" => i,
                "inverso" => n - i,
                "iguales" => 7,
                "tresValores" => azar.Next(3),      // p. ej. urgencia: estandar, express, critico
                "dosValores" => azar.Next(2),
                "organo" => i < n / 2 ? i : n - i,  // sube y baja
                _ => azar.Next(),
            };
        }

        return datos;
    }

    private static int[] Aleatorios(int n, int semilla = SemillaFija)
    {
        var azar = new Random(semilla);
        var datos = new int[n];
        for (int i = 0; i < n; i++)
        {
            datos[i] = azar.Next(-1_000_000, 1_000_000);
        }

        return datos;
    }

    [Theory]
    [MemberData(nameof(Tamanos))]
    public void Ordenar_AleatoriosDeVariosTamanos_IgualQueArraySort(int n)
    {
        int[] datos = Aleatorios(n);
        int[] esperado = (int[])datos.Clone();
        Array.Sort(esperado);

        OrdenarConLimite(datos, n, Comparer<int>.Default);

        Assert.Equal(esperado, datos);
    }

    [Theory]
    [MemberData(nameof(PatronesYTamanos))]
    public void Ordenar_Patron_IgualQueArraySort(string patron, int n)
    {
        int[] datos = GenerarPatron(patron, n);
        int[] esperado = (int[])datos.Clone();
        Array.Sort(esperado);

        OrdenarConLimite(datos, n, Comparer<int>.Default);

        Assert.Equal(esperado, datos);
    }

    [Fact]
    public void Ordenar_ContarMenorQueLength_NoTocaLoDeDespues()
    {
        int[] datos = Aleatorios(1_000);
        int[] original = (int[])datos.Clone();
        const int contar = 600;

        OrdenarConLimite(datos, contar, Comparer<int>.Default);

        int[] esperadoPrefijo = original[..contar];
        Array.Sort(esperadoPrefijo);
        Assert.Equal(esperadoPrefijo, datos[..contar]);
        Assert.Equal(original[contar..], datos[contar..]);
    }

    [Fact]
    public void Ordenar_ContarCero_NoModificaNada()
    {
        int[] datos = { 3, 1, 2 };

        Ordenar(datos, 0, null);

        Assert.Equal(new[] { 3, 1, 2 }, datos);
    }

    [Fact]
    public void Ordenar_ComparadorInverso_OrdenDescendente()
    {
        int[] datos = Aleatorios(10_000);
        int[] esperado = (int[])datos.Clone();
        Array.Sort(esperado);
        Array.Reverse(esperado);

        OrdenarConLimite(datos, datos.Length, new ComparadorInverso<int>());

        Assert.Equal(esperado, datos);
    }

    [Fact]
    public void Ordenar_StringsSinComparador_UsaOrdenOrdinal()
    {
        string[] datos = { "b", "B", "a", "á", "A", "GUIA-10", "GUIA-9", "guia-1", "Z", "ñ", "n" };
        string[] esperado = (string[])datos.Clone();
        Array.Sort(esperado, StringComparer.Ordinal);

        Ordenar(datos, datos.Length, null);

        Assert.Equal(esperado, datos);
    }

    [Fact]
    public void Ordenar_MuchasGuiasOrdinal_IgualQueArraySortOrdinal()
    {
        var azar = new Random(SemillaFija);
        var datos = new string[5_000];
        for (int i = 0; i < datos.Length; i++)
        {
            datos[i] = $"{(azar.Next(2) == 0 ? "GUIA" : "guia")}-{azar.Next(100_000):D6}";
        }

        string[] esperado = (string[])datos.Clone();
        Array.Sort(esperado, StringComparer.Ordinal);

        OrdenarConLimite(datos, datos.Length, StringComparer.Ordinal);

        Assert.Equal(esperado, datos);
    }

    [Fact]
    public void Ordenar_StringsConNulos_LosNulosVanPrimero()
    {
        string?[] datos = { "b", null, "a", null };

        Ordenar(datos, datos.Length, null);

        Assert.Equal(new[] { null, null, "a", "b" }, datos);
    }

    [Fact]
    public void Ordenar_EnterosSinComparador_UsaComparerDefault()
    {
        int[] datos = Aleatorios(500);
        int[] esperado = (int[])datos.Clone();
        Array.Sort(esperado);

        Ordenar(datos, datos.Length, null);

        Assert.Equal(esperado, datos);
    }

    [Fact]
    public void Ordenar_ValoresExtremos_SinDesbordamientos()
    {
        int[] datos = { int.MaxValue, 0, int.MinValue, -1, int.MaxValue, 1, int.MinValue };
        int[] esperado = (int[])datos.Clone();
        Array.Sort(esperado);

        Ordenar(datos, datos.Length, null);

        Assert.Equal(esperado, datos);
    }

    [Fact]
    public void Ordenar_DatosNulos_LanzaArgumentNull()
    {
        Assert.Throws<ArgumentNullException>(() => Ordenar<int>(null!, 0, null));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(4)]
    public void Ordenar_ContarFueraDeRango_LanzaArgumentOutOfRange(int contar)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Ordenar(new[] { 3, 2, 1 }, contar, null));
    }
}

public class QuickSortContratoTests : OrdenamientoContratoTests
{
    protected override void Ordenar<T>(T[] datos, int contar, IComparer<T>? comparador) => QuickSort.Ordenar(datos, contar, comparador);
}

public class MergeSortContratoTests : OrdenamientoContratoTests
{
    protected override void Ordenar<T>(T[] datos, int contar, IComparer<T>? comparador) => MergeSort.Ordenar(datos, contar, comparador);
}

public class HeapSortContratoTests : OrdenamientoContratoTests
{
    protected override void Ordenar<T>(T[] datos, int contar, IComparer<T>? comparador) => HeapSort.Ordenar(datos, contar, comparador);
}
