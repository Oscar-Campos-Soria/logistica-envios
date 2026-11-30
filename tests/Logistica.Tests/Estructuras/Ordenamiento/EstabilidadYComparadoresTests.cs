using Logistica.Estructuras.Ordenamiento;

namespace Logistica.Tests.Estructuras.Ordenamiento;

public class EstabilidadYComparadoresTests
{
    private sealed record Paquete(string Guia, int Urgencia, double Peso, string CodigoPostal);

    private static readonly IComparer<Paquete> PorUrgencia = Comparer<Paquete>.Create((a, b) => a.Urgencia.CompareTo(b.Urgencia));
    private static readonly IComparer<Paquete> PorPeso = Comparer<Paquete>.Create((a, b) => a.Peso.CompareTo(b.Peso));
    private static readonly IComparer<Paquete> PorCodigoPostal = Comparer<Paquete>.Create((a, b) => string.CompareOrdinal(a.CodigoPostal, b.CodigoPostal));

    // ---------------- Estabilidad de MergeSort ----------------

    [Theory]
    [InlineData(17)]
    [InlineData(1_000)]
    [InlineData(100_000)]
    public void MergeSort_ClavesRepetidas_ConservaOrdenOriginalEntreIguales(int n)
    {
        var azar = new Random(20261129);
        var pares = new (int Clave, int Indice)[n];
        for (int i = 0; i < n; i++)
        {
            pares[i] = (azar.Next(20), i);
        }

        MergeSort.Ordenar(pares, n, Comparer<(int Clave, int Indice)>.Create((a, b) => a.Clave.CompareTo(b.Clave)));

        for (int i = 1; i < n; i++)
        {
            Assert.True(pares[i - 1].Clave <= pares[i].Clave, $"Desordenado en {i}");
            if (pares[i - 1].Clave == pares[i].Clave)
            {
                Assert.True(pares[i - 1].Indice < pares[i].Indice, $"Inestable en {i}: {pares[i - 1]} antes de {pares[i]}");
            }
        }
    }

    [Fact]
    public void MergeSort_PorCodigoPostalTrasUrgencia_ConservaUrgenciaDentroDeCadaCodigo()
    {
        // Caso de uso real: primero por urgencia, despues (estable) por CP -> dentro de cada CP siguen por urgencia.
        var azar = new Random(7);
        var paquetes = new Paquete[2_000];
        for (int i = 0; i < paquetes.Length; i++)
        {
            paquetes[i] = new Paquete($"GUIA-{i:D6}", azar.Next(3), azar.Next(1, 50), $"257{azar.Next(10)}0");
        }

        MergeSort.Ordenar(paquetes, paquetes.Length, PorUrgencia);
        MergeSort.Ordenar(paquetes, paquetes.Length, PorCodigoPostal);

        for (int i = 1; i < paquetes.Length; i++)
        {
            int cp = string.CompareOrdinal(paquetes[i - 1].CodigoPostal, paquetes[i].CodigoPostal);
            Assert.True(cp <= 0);
            if (cp == 0)
            {
                Assert.True(paquetes[i - 1].Urgencia <= paquetes[i].Urgencia, $"Se perdio el orden por urgencia en {i}");
            }
        }
    }

    // ---------------- InsercionSort ----------------

    [Fact]
    public void InsercionSort_RangoInterno_SoloOrdenaEseRango()
    {
        int[] datos = { 9, 5, 3, 4, 1, 0 };

        InsercionSort.Ordenar(datos, 1, 4, Comparer<int>.Default);

        Assert.Equal(new[] { 9, 1, 3, 4, 5, 0 }, datos);
    }

    [Fact]
    public void InsercionSort_RangoVacioYUnElemento_NoHaceNada()
    {
        int[] datos = { 2, 1 };

        InsercionSort.Ordenar(datos, 0, -1, Comparer<int>.Default); // vacio
        InsercionSort.Ordenar(datos, 1, 1, Comparer<int>.Default);  // un elemento
        InsercionSort.Ordenar(datos, 2, 1, Comparer<int>.Default);  // vacio al final

        Assert.Equal(new[] { 2, 1 }, datos);
    }

    [Fact]
    public void InsercionSort_EsEstable()
    {
        var pares = new (int Clave, char Letra)[] { (2, 'a'), (1, 'b'), (2, 'c'), (1, 'd'), (2, 'e') };

        InsercionSort.Ordenar(pares, 0, pares.Length - 1, Comparer<(int Clave, char Letra)>.Create((x, y) => x.Clave.CompareTo(y.Clave)));

        Assert.Equal(new[] { (1, 'b'), (1, 'd'), (2, 'a'), (2, 'c'), (2, 'e') }, pares);
    }

    [Fact]
    public void InsercionSort_OrdenInverso_ComparacionesCuadraticas()
    {
        const int n = 1_000;
        var datos = new int[n];
        for (int i = 0; i < n; i++)
        {
            datos[i] = n - i;
        }

        var contador = new ComparadorContador<int>(Comparer<int>.Default);
        InsercionSort.Ordenar(datos, 0, n - 1, contador);

        Assert.Equal((long)n * (n - 1) / 2, contador.Comparaciones); // exactamente n(n-1)/2
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, 3)]
    [InlineData(2, 0)]
    [InlineData(4, 3)]
    public void InsercionSort_RangoInvalido_LanzaArgumentOutOfRange(int inicio, int fin)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => InsercionSort.Ordenar(new[] { 3, 2, 1 }, inicio, fin, Comparer<int>.Default));
    }

    [Fact]
    public void InsercionSort_ArgumentosNulos_LanzanArgumentNull()
    {
        Assert.Throws<ArgumentNullException>(() => InsercionSort.Ordenar<int>(null!, 0, -1, Comparer<int>.Default));
        Assert.Throws<ArgumentNullException>(() => InsercionSort.Ordenar(new[] { 1 }, 0, 0, null!));
    }

    // ---------------- ComparadorCompuesto / ComparadorInverso ----------------

    [Fact]
    public void ComparadorCompuesto_UrgenciaYLuegoPeso_DesempataCorrectamente()
    {
        Paquete[] paquetes =
        {
            new("G1", 2, 5.0, "25700"),
            new("G2", 1, 9.5, "25700"),
            new("G3", 2, 1.0, "25700"),
            new("G4", 1, 3.2, "25700"),
            new("G5", 0, 7.0, "25700"),
            new("G6", 2, 1.0, "25700"), // empata con G3 en urgencia y peso
        };
        var comparador = new ComparadorCompuesto<Paquete>(PorUrgencia, PorPeso);

        MergeSort.Ordenar(paquetes, paquetes.Length, comparador); // estable: G3 antes que G6

        Assert.Equal(new[] { "G5", "G4", "G2", "G3", "G6", "G1" }, paquetes.Select(p => p.Guia).ToArray());
        Assert.Equal(2, comparador.CantidadCriterios);
    }

    [Fact]
    public void ComparadorCompuesto_ConQuickSortYPesoDescendente_OrdenCorrecto()
    {
        var azar = new Random(11);
        var paquetes = new Paquete[5_000];
        for (int i = 0; i < paquetes.Length; i++)
        {
            paquetes[i] = new Paquete($"G{i}", azar.Next(3), azar.Next(1, 100), "0");
        }

        var comparador = new ComparadorCompuesto<Paquete>(PorUrgencia, new ComparadorInverso<Paquete>(PorPeso));
        QuickSort.Ordenar(paquetes, paquetes.Length, new ComparadorContador<Paquete>(comparador, limite: 5_000_000));

        for (int i = 1; i < paquetes.Length; i++)
        {
            Paquete a = paquetes[i - 1];
            Paquete b = paquetes[i];
            Assert.True(a.Urgencia < b.Urgencia || (a.Urgencia == b.Urgencia && a.Peso >= b.Peso), $"Mal orden en {i}: {a} / {b}");
        }
    }

    [Fact]
    public void ComparadorCompuesto_TodosLosCriteriosEmpatan_DevuelveCero()
    {
        var comparador = new ComparadorCompuesto<Paquete>(PorUrgencia, PorPeso);

        Assert.Equal(0, comparador.Compare(new Paquete("A", 1, 2, "x"), new Paquete("B", 1, 2, "y")));
    }

    [Fact]
    public void ComparadorCompuesto_SinCriterios_LanzaArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new ComparadorCompuesto<int>());
    }

    [Fact]
    public void ComparadorCompuesto_CriterioNulo_LanzaArgumentNull()
    {
        Assert.Throws<ArgumentNullException>(() => new ComparadorCompuesto<int>(Comparer<int>.Default, null!));
        Assert.Throws<ArgumentNullException>(() => new ComparadorCompuesto<int>(null!));
    }

    [Fact]
    public void ComparadorCompuesto_CopiaElArreglo_CambiosExternosNoLoAfectan()
    {
        IComparer<int>[] criterios = { Comparer<int>.Default };
        var comparador = new ComparadorCompuesto<int>(criterios);

        criterios[0] = new ComparadorInverso<int>();

        Assert.True(comparador.Compare(1, 2) < 0);
    }

    [Fact]
    public void ComparadorInverso_InvierteYNoDesbordaConIntMinValue()
    {
        var extremo = Comparer<int>.Create((a, b) => a < b ? int.MinValue : a > b ? int.MaxValue : 0);
        var inverso = new ComparadorInverso<int>(extremo);

        Assert.True(inverso.Compare(1, 2) > 0); // -int.MinValue seguiria siendo negativo
        Assert.True(inverso.Compare(2, 1) < 0);
        Assert.Equal(0, inverso.Compare(3, 3));
    }

    [Fact]
    public void ComparadorInverso_StringSinBase_UsaOrdinalInvertido()
    {
        var inverso = new ComparadorInverso<string>();

        Assert.True(inverso.Compare("a", "B") < 0); // ordinal: 'B' (66) < 'a' (97); invertido: "a" va primero
    }
}
