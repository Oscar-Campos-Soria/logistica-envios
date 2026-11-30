using Logistica.Estructuras.Busqueda;

namespace Logistica.Tests.Estructuras;

/// <summary>
/// Casos comunes a ambas busquedas (se ejecutan con cada algoritmo) y casos propios de cada una.
/// Los datos de los casos comunes estan ordenados para que la busqueda binaria sea aplicable.
/// </summary>
public class BusquedaTests
{
    public static TheoryData<string> Algoritmos => new() { "Secuencial", "Binaria" };

    private static int Buscar(string algoritmo, int[] datos, int contar, int objetivo) => algoritmo switch
    {
        "Secuencial" => BusquedaSecuencial.Buscar(datos, contar, objetivo),
        _ => BusquedaBinaria.Buscar(datos, contar, objetivo),
    };

    private static readonly int[] Ordenados = { 10, 20, 30, 40, 50, 60, 70 };

    // ---------------- Casos comunes ----------------

    [Theory]
    [MemberData(nameof(Algoritmos))]
    public void Buscar_ObjetivoAlInicio_DevuelveCero(string algoritmo)
    {
        Assert.Equal(0, Buscar(algoritmo, Ordenados, Ordenados.Length, 10));
    }

    [Theory]
    [MemberData(nameof(Algoritmos))]
    public void Buscar_ObjetivoEnMedio_DevuelveSuIndice(string algoritmo)
    {
        Assert.Equal(3, Buscar(algoritmo, Ordenados, Ordenados.Length, 40));
        Assert.Equal(1, Buscar(algoritmo, Ordenados, Ordenados.Length, 20));
    }

    [Theory]
    [MemberData(nameof(Algoritmos))]
    public void Buscar_ObjetivoAlFinal_DevuelveUltimoIndice(string algoritmo)
    {
        Assert.Equal(6, Buscar(algoritmo, Ordenados, Ordenados.Length, 70));
    }

    [Theory]
    [MemberData(nameof(Algoritmos))]
    public void Buscar_ObjetivoMenorQueTodos_DevuelveMenosUno(string algoritmo)
    {
        Assert.Equal(-1, Buscar(algoritmo, Ordenados, Ordenados.Length, 5));
    }

    [Theory]
    [MemberData(nameof(Algoritmos))]
    public void Buscar_ObjetivoMayorQueTodos_DevuelveMenosUno(string algoritmo)
    {
        Assert.Equal(-1, Buscar(algoritmo, Ordenados, Ordenados.Length, 99));
    }

    [Theory]
    [MemberData(nameof(Algoritmos))]
    public void Buscar_ObjetivoIntermedioAusente_DevuelveMenosUno(string algoritmo)
    {
        Assert.Equal(-1, Buscar(algoritmo, Ordenados, Ordenados.Length, 35));
    }

    [Theory]
    [MemberData(nameof(Algoritmos))]
    public void Buscar_ArregloVacio_DevuelveMenosUno(string algoritmo)
    {
        Assert.Equal(-1, Buscar(algoritmo, Array.Empty<int>(), 0, 1));
    }

    [Theory]
    [MemberData(nameof(Algoritmos))]
    public void Buscar_ContarCeroEnArregloConDatos_NoEncuentraNada(string algoritmo)
    {
        Assert.Equal(-1, Buscar(algoritmo, Ordenados, 0, 10));
    }

    [Theory]
    [MemberData(nameof(Algoritmos))]
    public void Buscar_UnSoloElemento_EncuentraONo(string algoritmo)
    {
        int[] uno = { 42 };

        Assert.Equal(0, Buscar(algoritmo, uno, 1, 42));
        Assert.Equal(-1, Buscar(algoritmo, uno, 1, 41));
        Assert.Equal(-1, Buscar(algoritmo, uno, 1, 43));
    }

    [Theory]
    [MemberData(nameof(Algoritmos))]
    public void Buscar_ContarMenorQueLength_NoVeMasAllaDeContar(string algoritmo)
    {
        // Simula el arreglo interno de un ArregloDinamico: capacidad 7, solo 4 posiciones validas.
        Assert.Equal(3, Buscar(algoritmo, Ordenados, 4, 40));
        Assert.Equal(-1, Buscar(algoritmo, Ordenados, 4, 50));
        Assert.Equal(-1, Buscar(algoritmo, Ordenados, 4, 70));
    }

    [Theory]
    [MemberData(nameof(Algoritmos))]
    public void Buscar_DatosNulos_LanzaArgumentNull(string algoritmo)
    {
        Assert.Throws<ArgumentNullException>(() => Buscar(algoritmo, null!, 0, 1));
    }

    [Theory]
    [MemberData(nameof(Algoritmos))]
    public void Buscar_ContarNegativo_LanzaArgumentOutOfRange(string algoritmo)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Buscar(algoritmo, Ordenados, -1, 10));
    }

    [Theory]
    [MemberData(nameof(Algoritmos))]
    public void Buscar_ContarMayorQueLength_LanzaArgumentOutOfRange(string algoritmo)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Buscar(algoritmo, Ordenados, Ordenados.Length + 1, 10));
    }

    [Theory]
    [MemberData(nameof(Algoritmos))]
    public void Buscar_ValoresRepetidos_DevuelvePrimeraAparicion(string algoritmo)
    {
        int[] repetidos = { 1, 2, 2, 2, 2, 3, 3 };

        Assert.Equal(1, Buscar(algoritmo, repetidos, repetidos.Length, 2));
        Assert.Equal(5, Buscar(algoritmo, repetidos, repetidos.Length, 3));
    }

    [Theory]
    [MemberData(nameof(Algoritmos))]
    public void Buscar_100000Ordenados_IgualQueArrayBinarySearch(string algoritmo)
    {
        const int n = 100_000;
        var datos = new int[n];
        for (int i = 0; i < n; i++)
        {
            datos[i] = i * 3; // valores unicos con huecos: hay objetivos ausentes intermedios
        }

        var azar = new Random(20261129);
        int pruebas = algoritmo == "Secuencial" ? 300 : 20_000; // la secuencial es O(n) por busqueda
        for (int p = 0; p < pruebas; p++)
        {
            int objetivo = azar.Next(-10, (n * 3) + 10);
            int nativo = Array.BinarySearch(datos, objetivo); // permitido en pruebas: oraculo
            int esperado = nativo >= 0 ? nativo : -1;

            Assert.Equal(esperado, Buscar(algoritmo, datos, n, objetivo));
        }

        Assert.Equal(0, Buscar(algoritmo, datos, n, 0));
        Assert.Equal(n - 1, Buscar(algoritmo, datos, n, (n - 1) * 3));
    }

    // ---------------- Casos propios ----------------

    [Fact]
    public void Secuencial_DatosDesordenados_EncuentraPrimeraAparicion()
    {
        int[] desordenados = { 9, 4, 7, 4, 1 };

        Assert.Equal(1, BusquedaSecuencial.Buscar(desordenados, desordenados.Length, 4));
        Assert.Equal(4, BusquedaSecuencial.Buscar(desordenados, desordenados.Length, 1));
    }

    [Fact]
    public void Secuencial_ComparadorPropio_LoUsa()
    {
        string[] guias = { "GUIA-1", "guia-2" };

        Assert.Equal(-1, BusquedaSecuencial.Buscar(guias, 2, "GUIA-2"));
        Assert.Equal(1, BusquedaSecuencial.Buscar(guias, 2, "GUIA-2", StringComparer.OrdinalIgnoreCase));
    }

    [Fact]
    public void Secuencial_BuscarNull_EncuentraLaPosicionNula()
    {
        string?[] datos = { "a", null, "b" };

        Assert.Equal(1, BusquedaSecuencial.Buscar(datos, 3, null));
    }

    [Fact]
    public void Binaria_ComparadorInvertido_RequiereArregloOrdenadoDescendente()
    {
        int[] descendentes = { 70, 50, 30, 10 };
        var invertido = Comparer<int>.Create((a, b) => b.CompareTo(a));

        Assert.Equal(2, BusquedaBinaria.Buscar(descendentes, 4, 30, invertido));
        Assert.Equal(-1, BusquedaBinaria.Buscar(descendentes, 4, 40, invertido));
    }

    [Fact]
    public void Binaria_GuiasOrdenadas_UsaOrdenOrdinalPorDefecto()
    {
        string[] guias = { "GUIA-000001", "GUIA-000002", "GUIA-000010", "guia-000003" }; // ordinal: mayusculas antes

        Assert.Equal(2, BusquedaBinaria.Buscar(guias, guias.Length, "GUIA-000010"));
        Assert.Equal(3, BusquedaBinaria.Buscar(guias, guias.Length, "guia-000003"));
    }

    [Fact]
    public void Binaria_NumeroDeComparaciones_EsLogaritmico()
    {
        const int n = 1 << 20; // 1,048,576
        var datos = new int[n];
        for (int i = 0; i < n; i++)
        {
            datos[i] = i;
        }

        int comparaciones = 0;
        var contador = Comparer<int>.Create((a, b) =>
        {
            comparaciones++;
            return a.CompareTo(b);
        });

        BusquedaBinaria.Buscar(datos, n, 777_777, contador);

        Assert.True(comparaciones <= 21, $"Comparaciones: {comparaciones}"); // floor(log2 n) + 1 = 21
    }
}
