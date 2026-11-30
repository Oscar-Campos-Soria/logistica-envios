using Logistica.Estructuras.Ordenamiento;
using Xunit.Abstractions;

namespace Logistica.Tests.Estructuras.Ordenamiento;

public class QuickSortTests
{
    private readonly ITestOutputHelper _salida;

    public QuickSortTests(ITestOutputHelper salida)
    {
        _salida = salida;
    }

    /// <summary>Cota de profundidad: cada llamada recursiva recibe a lo mas la mitad del rango.</summary>
    private static int CotaProfundidad(int n) => (int)Math.Floor(Math.Log2(n)) + 1;

    [Fact]
    public void UmbralInsercion_Es16()
    {
        Assert.Equal(16, QuickSort.UmbralInsercion);
    }

    [Fact]
    public void Ordenar_MillonYaOrdenado_SinDesbordarLaPilaYProfundidadLogaritmica()
    {
        const int n = 1_000_000;
        var datos = new int[n];
        for (int i = 0; i < n; i++)
        {
            datos[i] = i;
        }

        var contador = new ComparadorContador<int>(Comparer<int>.Default, limite: (long)(3 * ComparadorContador<int>.NLogN(n)));
        QuickSort.Ordenar(datos, n, contador);

        for (int i = 0; i < n; i++)
        {
            Assert.Equal(i, datos[i]);
        }

        int profundidad = QuickSort.ProfundidadMaximaUltimaLlamada;
        _salida.WriteLine($"1,000,000 ordenados: profundidad {profundidad}, {contador.Comparaciones:N0} comparaciones");
        Assert.True(profundidad <= CotaProfundidad(n), $"Profundidad {profundidad} > {CotaProfundidad(n)}");
    }

    [Fact]
    public void Ordenar_MillonEnOrdenInverso_ProfundidadLogaritmica()
    {
        const int n = 1_000_000;
        var datos = new int[n];
        for (int i = 0; i < n; i++)
        {
            datos[i] = n - i;
        }

        QuickSort.Ordenar(datos, n, new ComparadorContador<int>(Comparer<int>.Default, limite: (long)(3 * ComparadorContador<int>.NLogN(n))));

        Assert.Equal(1, datos[0]);
        Assert.Equal(n, datos[^1]);
        Assert.True(QuickSort.ProfundidadMaximaUltimaLlamada <= CotaProfundidad(n));
    }

    /// <summary>
    /// Comparador ADVERSARIO de McIlroy ("A Killer Adversary for Quicksort", 1999). Los elementos son indices
    /// cuyo valor se decide sobre la marcha: todos empiezan como "gas" (mayor que cualquier valor fijo) y el
    /// adversario congela con el siguiente valor mas pequeno al que parezca ser el candidato a pivote. Asi cada
    /// pivote queda junto al extremo inferior y TODAS las particiones salen desbalanceadas: es el peor caso
    /// O(n^2) de cualquier QuickSort que elija el pivote con O(1) comparaciones (incluida la mediana de tres).
    /// Es consistente: un valor congelado nunca cambia y el gas siempre es mayor que lo congelado.
    /// </summary>
    private sealed class AdversarioMcIlroy : IComparer<int>
    {
        private readonly int[] _valor;
        private readonly int _gas;
        private int _congelados;
        private int _candidato = -1;

        public AdversarioMcIlroy(int n)
        {
            _gas = n;
            _valor = new int[n];
            Array.Fill(_valor, _gas);
        }

        public long Comparaciones { get; private set; }

        public int ValorDe(int elemento) => _valor[elemento];

        public int Compare(int x, int y)
        {
            Comparaciones++;
            if (_valor[x] == _gas && _valor[y] == _gas)
            {
                Congelar(x == _candidato ? x : y);
            }

            if (_valor[x] == _gas)
            {
                _candidato = x;
            }
            else if (_valor[y] == _gas)
            {
                _candidato = y;
            }

            return _valor[x].CompareTo(_valor[y]);
        }

        private void Congelar(int elemento) => _valor[elemento] = _congelados++;
    }

    [Fact]
    public void Ordenar_EntradaAdversaria_PeorCasoCuadraticoPeroPilaLogaritmica()
    {
        // Documenta el peor caso O(n^2) y demuestra que, aun asi, recursion-sobre-la-menor mantiene la pila en O(log n).
        const int n = 5_000;
        var datos = new int[n];
        for (int i = 0; i < n; i++)
        {
            datos[i] = i;
        }

        var adversario = new AdversarioMcIlroy(n);
        QuickSort.Ordenar(datos, n, adversario);

        for (int i = 1; i < n; i++)
        {
            Assert.True(adversario.ValorDe(datos[i - 1]) <= adversario.ValorDe(datos[i]), $"Desordenado en {i}");
        }

        int profundidad = QuickSort.ProfundidadMaximaUltimaLlamada;
        double nLogN = ComparadorContador<int>.NLogN(n);
        _salida.WriteLine($"Adversario de McIlroy, n = {n:N0}: {adversario.Comparaciones:N0} comparaciones " +
                          $"({adversario.Comparaciones / nLogN:F1} n log2 n; n^2/4 = {(long)n * n / 4:N0}); profundidad {profundidad}");

        Assert.True(adversario.Comparaciones > 10 * nLogN, "El adversario deberia forzar un costo muy superior a n log n");
        Assert.True(profundidad <= CotaProfundidad(n), $"Profundidad {profundidad} > {CotaProfundidad(n)}");
    }

    [Fact]
    public void Ordenar_NoEsEstable_EvidenciaConClavesRepetidas()
    {
        // EVIDENCIA (no requisito): con este caso fijo la particion de 3 vias invierte el orden de algunos iguales.
        // Lo que SI se exige es que el resultado quede ordenado por clave.
        var azar = new Random(20261129);
        var pares = new (int Clave, int Indice)[1_000];
        for (int i = 0; i < pares.Length; i++)
        {
            pares[i] = (azar.Next(10), i);
        }

        QuickSort.Ordenar(pares, pares.Length, Comparer<(int Clave, int Indice)>.Create((a, b) => a.Clave.CompareTo(b.Clave)));

        bool estable = true;
        for (int i = 1; i < pares.Length; i++)
        {
            Assert.True(pares[i - 1].Clave <= pares[i].Clave);
            if (pares[i - 1].Clave == pares[i].Clave && pares[i - 1].Indice > pares[i].Indice)
            {
                estable = false;
            }
        }

        Assert.False(estable, "En este caso QuickSort deberia haber reordenado elementos con la misma clave");
    }
}
