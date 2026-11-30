using Logistica.Dominio.Entidades;
using Logistica.Dominio.Enumeraciones;
using Logistica.Servicios.Lotes;

namespace Logistica.Tests.Servicios;

public class LotesTests
{
    private static Paquete[] LoteAleatorio(int n, int semilla = 20261129)
    {
        var azar = new Random(semilla);
        var lote = new Paquete[n];
        for (int i = 0; i < n; i++)
        {
            lote[i] = new Paquete($"GUIA-{azar.Next(1_000_000):D6}{i:D4}", azar.Next(1, 40), $"257{azar.Next(5)}0", (Prioridad)azar.Next(2), 1);
        }

        return lote;
    }

    public static TheoryData<CriterioOrden, AlgoritmoOrden> Combinaciones
    {
        get
        {
            var datos = new TheoryData<CriterioOrden, AlgoritmoOrden>();
            foreach (CriterioOrden c in Enum.GetValues<CriterioOrden>())
            {
                foreach (AlgoritmoOrden a in Enum.GetValues<AlgoritmoOrden>())
                {
                    datos.Add(c, a);
                }
            }

            return datos;
        }
    }

    [Theory]
    [MemberData(nameof(Combinaciones))]
    public void Ordenar_CadaCriterioYAlgoritmo_QuedaOrdenadoYEsPermutacionDelOriginal(CriterioOrden criterio, AlgoritmoOrden algoritmo)
    {
        Paquete[] lote = LoteAleatorio(2_000);
        Paquete[] original = (Paquete[])lote.Clone();
        IComparer<Paquete> comparador = ServicioOrdenamientoLotes.ComparadorPara(criterio);

        Paquete[] ordenado = ServicioOrdenamientoLotes.Ordenar(lote, criterio, algoritmo);

        Assert.Equal(original, lote); // el lote original no se toco
        Assert.NotSame(lote, ordenado);
        for (int i = 1; i < ordenado.Length; i++)
        {
            Assert.True(comparador.Compare(ordenado[i - 1], ordenado[i]) <= 0, $"Desordenado en {i}");
        }

        Assert.Equal(lote.Select(p => p.NumeroGuia).Order(StringComparer.Ordinal), ordenado.Select(p => p.NumeroGuia).Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData(AlgoritmoOrden.QuickSort)]
    [InlineData(AlgoritmoOrden.MergeSort)]
    [InlineData(AlgoritmoOrden.HeapSort)]
    public void Ordenar_Descendente_PesoDeMayorAMenor(AlgoritmoOrden algoritmo)
    {
        Paquete[] ordenado = ServicioOrdenamientoLotes.Ordenar(LoteAleatorio(500), CriterioOrden.Peso, algoritmo, descendente: true);

        for (int i = 1; i < ordenado.Length; i++)
        {
            Assert.True(ordenado[i - 1].PesoKg >= ordenado[i].PesoKg);
        }
    }

    [Fact]
    public void Ordenar_MergeSort_EsEstableIgualQueOrderBy()
    {
        Paquete[] lote = LoteAleatorio(3_000);

        Paquete[] ordenado = ServicioOrdenamientoLotes.Ordenar(lote, CriterioOrden.CodigoPostal, AlgoritmoOrden.MergeSort);

        Assert.Equal(lote.OrderBy(p => p.CodigoPostal, StringComparer.Ordinal).ToArray(), ordenado); // OrderBy es estable
    }

    [Theory]
    [InlineData(AlgoritmoOrden.QuickSort)]
    [InlineData(AlgoritmoOrden.MergeSort)]
    [InlineData(AlgoritmoOrden.HeapSort)]
    public void Ordenar_LoteVacioYDeUnElemento(AlgoritmoOrden algoritmo)
    {
        Assert.Empty(ServicioOrdenamientoLotes.Ordenar(Array.Empty<Paquete>(), CriterioOrden.Peso, algoritmo));

        Paquete unico = LoteAleatorio(1)[0];
        Paquete[] uno = ServicioOrdenamientoLotes.Ordenar(new[] { unico }, CriterioOrden.Urgencia, algoritmo);
        Assert.Same(unico, Assert.Single(uno));
    }

    [Fact]
    public void PorUrgenciaLuegoPeso_ExpressPrimeroYDentroDeCadaUrgenciaPorPeso()
    {
        Paquete[] ordenado = ServicioOrdenamientoLotes.Ordenar(LoteAleatorio(1_000), CriterioOrden.UrgenciaLuegoPeso);

        for (int i = 1; i < ordenado.Length; i++)
        {
            Paquete a = ordenado[i - 1];
            Paquete b = ordenado[i];
            Assert.True(a.Prioridad < b.Prioridad || (a.Prioridad == b.Prioridad && a.PesoKg <= b.PesoKg));
        }
    }

    [Fact]
    public void OrdenarEstable_VariosCriterios_IgualQueOrderByThenBy()
    {
        Paquete[] lote = LoteAleatorio(3_000);

        Paquete[] ordenado = ServicioOrdenamientoLotes.OrdenarEstable(lote, CriterioOrden.Urgencia, CriterioOrden.CodigoPostal, CriterioOrden.Peso);

        Paquete[] esperado = lote
            .OrderBy(p => (int)p.Prioridad)
            .ThenBy(p => p.CodigoPostal, StringComparer.Ordinal)
            .ThenBy(p => p.PesoKg)
            .ToArray();
        Assert.Equal(esperado, ordenado);
    }

    [Fact]
    public void OrdenarEstable_UnCriterio_EquivaleAMergeSort()
    {
        Paquete[] lote = LoteAleatorio(500);

        Assert.Equal(
            ServicioOrdenamientoLotes.Ordenar(lote, CriterioOrden.Peso, AlgoritmoOrden.MergeSort),
            ServicioOrdenamientoLotes.OrdenarEstable(lote, CriterioOrden.Peso));
    }

    [Fact]
    public void ArgumentosInvalidos_Lanzan()
    {
        Paquete[] lote = LoteAleatorio(3);

        Assert.Throws<ArgumentNullException>(() => ServicioOrdenamientoLotes.Ordenar(null!, CriterioOrden.Peso));
        Assert.Throws<ArgumentNullException>(() => ServicioOrdenamientoLotes.Ordenar(new Paquete[] { lote[0], null! }, CriterioOrden.Peso));
        Assert.Throws<ArgumentOutOfRangeException>(() => ServicioOrdenamientoLotes.Ordenar(lote, (CriterioOrden)99));
        Assert.Throws<ArgumentOutOfRangeException>(() => ServicioOrdenamientoLotes.Ordenar(lote, CriterioOrden.Peso, (AlgoritmoOrden)99));
        Assert.Throws<ArgumentException>(() => ServicioOrdenamientoLotes.OrdenarEstable(lote));
        Assert.Throws<ArgumentNullException>(() => ServicioOrdenamientoLotes.OrdenarEstable(lote, null!));
    }
}
