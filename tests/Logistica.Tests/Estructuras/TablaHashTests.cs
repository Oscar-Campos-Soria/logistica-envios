using Logistica.Estructuras.NoLineales.Hash;

namespace Logistica.Tests.Estructuras;

public class TablaHashTests
{
    /// <summary>Funcion de dispersion degenerada: todas las claves colisionan en la misma cubeta.</summary>
    private sealed class DispersionConstante<T> : IFuncionDispersion<T>
    {
        public uint Dispersar(T clave) => 42;
    }

    /// <summary>Dispersion identidad (sin mezcla), para mostrar por que hace falta fmix32.</summary>
    private sealed class DispersionIdentidad : IFuncionDispersion<int>
    {
        public uint Dispersar(int clave) => unchecked((uint)clave);
    }

    [Fact]
    public void Constructor_PorDefecto_16CubetasYMetricasEnCero()
    {
        var tabla = new TablaHash<string, int>();

        Assert.Equal(16, tabla.CantidadCubetas);
        Assert.Equal(0.0, tabla.FactorCarga);
        Assert.Equal(0, tabla.CubetasOcupadas);
        Assert.Equal(0, tabla.LongitudMaximaCadena);
        Assert.Equal(0, tabla.TotalRehashes);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    [InlineData(3, 4)]
    [InlineData(10, 16)]
    [InlineData(16, 16)]
    [InlineData(17, 32)]
    public void Constructor_CubetasIniciales_SeRedondeanAPotenciaDeDos(int pedidas, int esperadas)
    {
        Assert.Equal(esperadas, new TablaHash<int, int>(pedidas).CantidadCubetas);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData((1 << 30) + 1)]
    public void Constructor_CubetasInvalidas_LanzaArgumentOutOfRange(int cubetas)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new TablaHash<int, int>(cubetas));
    }

    [Fact]
    public void Agregar_HastaFactorCarga075_NoHaceRehash()
    {
        var tabla = new TablaHash<int, int>(16);
        for (int i = 0; i < 12; i++)
        {
            tabla.Agregar(i, i);
        }

        Assert.Equal(16, tabla.CantidadCubetas);
        Assert.Equal(0.75, tabla.FactorCarga);
        Assert.Equal(0, tabla.TotalRehashes);
    }

    [Fact]
    public void Agregar_SuperandoFactorCarga075_DuplicaCubetasYConservaTodo()
    {
        var tabla = new TablaHash<int, int>(16);
        for (int i = 0; i < 13; i++)
        {
            tabla.Agregar(i, i * 10);
        }

        Assert.Equal(32, tabla.CantidadCubetas);
        Assert.Equal(1, tabla.TotalRehashes);
        Assert.True(tabla.FactorCarga <= TablaHash<int, int>.FactorCargaMaximo);
        for (int i = 0; i < 13; i++)
        {
            Assert.Equal(i * 10, tabla[i]);
        }
    }

    [Fact]
    public void Agregar_100000Claves_FactorCargaSiempreAcotadoYRehashesLogaritmicos()
    {
        var tabla = new TablaHash<int, int>();
        for (int i = 0; i < 100_000; i++)
        {
            tabla.Agregar(i, i);
            Assert.True(tabla.FactorCarga <= 0.75);
        }

        // 16 -> 262144 cubetas: 14 duplicaciones.
        Assert.Equal(262_144, tabla.CantidadCubetas);
        Assert.Equal(14, tabla.TotalRehashes);
    }

    [Fact]
    public void Indexador_ReemplazarValor_NoProvocaRehash()
    {
        var tabla = new TablaHash<int, int>(16);
        for (int i = 0; i < 12; i++)
        {
            tabla.Agregar(i, i);
        }

        tabla[0] = 100; // clave existente: no aumenta Contar

        Assert.Equal(0, tabla.TotalRehashes);
        Assert.Equal(12, tabla.Contar);
    }

    [Fact]
    public void ColisionTotal_TodasEnUnaCubeta_SigueSiendoCorrecta()
    {
        var tabla = new TablaHash<string, int>(funcionDispersion: new DispersionConstante<string>());
        for (int i = 0; i < 200; i++)
        {
            tabla.Agregar($"G{i}", i);
        }

        Assert.Equal(1, tabla.CubetasOcupadas);
        Assert.Equal(200, tabla.LongitudMaximaCadena); // peor caso O(n)
        for (int i = 0; i < 200; i++)
        {
            Assert.Equal(i, tabla[$"G{i}"]);
        }

        Assert.Throws<Logistica.Estructuras.Excepciones.ClaveDuplicadaException>(() => tabla.Agregar("G7", 0));
    }

    [Fact]
    public void ColisionTotal_EliminarCabezaMedioYFinDeLaCadena_Funciona()
    {
        var tabla = new TablaHash<string, int>(funcionDispersion: new DispersionConstante<string>());
        tabla.Agregar("A", 1);
        tabla.Agregar("B", 2);
        tabla.Agregar("C", 3);
        tabla.Agregar("D", 4); // la insercion es al inicio: cadena D -> C -> B -> A

        Assert.True(tabla.Eliminar("D")); // cabeza
        Assert.True(tabla.Eliminar("B")); // medio
        Assert.True(tabla.Eliminar("A")); // final

        Assert.Equal(1, tabla.Contar);
        Assert.Equal(3, tabla["C"]);
        Assert.Equal(1, tabla.LongitudMaximaCadena);
        Assert.True(tabla.Eliminar("C"));
        Assert.Equal(0, tabla.CubetasOcupadas);
    }

    [Fact]
    public void CubetasOcupadas_SeMantieneAlAgregarYEliminar()
    {
        var tabla = new TablaHash<int, int>(1024);
        for (int i = 0; i < 500; i++)
        {
            tabla.Agregar(i, i);
        }

        int ocupadasRecalculadas = ContarCubetasOcupadasPorFuerzaBruta(tabla);
        Assert.Equal(ocupadasRecalculadas, tabla.CubetasOcupadas);

        for (int i = 0; i < 500; i += 2)
        {
            tabla.Eliminar(i);
        }

        Assert.Equal(ContarCubetasOcupadasPorFuerzaBruta(tabla), tabla.CubetasOcupadas);
    }

    /// <summary>Oraculo: cubetas distintas usadas por las claves actuales (misma dispersion que la tabla).</summary>
    private static int ContarCubetasOcupadasPorFuerzaBruta(TablaHash<int, int> tabla)
    {
        var dispersion = new DispersionGenerica<int>();
        var usadas = new HashSet<uint>();
        foreach (int clave in tabla.Claves())
        {
            usadas.Add(dispersion.Dispersar(clave) & (uint)(tabla.CantidadCubetas - 1));
        }

        return usadas.Count;
    }

    [Fact]
    public void Limpiar_ConservaCubetasYRehashes()
    {
        var tabla = new TablaHash<int, int>(16);
        for (int i = 0; i < 20; i++)
        {
            tabla.Agregar(i, i);
        }

        tabla.Limpiar();

        Assert.Equal(32, tabla.CantidadCubetas);
        Assert.Equal(1, tabla.TotalRehashes);
        Assert.Equal(0, tabla.CubetasOcupadas);
        Assert.Equal(0, tabla.LongitudMaximaCadena);
    }

    [Fact]
    public void ComparadorSinDistinguirMayusculas_UsaDispersionCoherente()
    {
        // Si la tabla usara FNV-1a (ordinal) con este comparador, "guia-1" y "GUIA-1" caerian en
        // cubetas distintas y la busqueda fallaria. Por eso, con comparador propio, se usa DispersionGenerica.
        var tabla = new TablaHash<string, int>(comparadorIgualdad: StringComparer.OrdinalIgnoreCase);
        tabla.Agregar("guia-1", 1);

        Assert.True(tabla.Contiene("GUIA-1"));
        Assert.Throws<Logistica.Estructuras.Excepciones.ClaveDuplicadaException>(() => tabla.Agregar("Guia-1", 2));
    }

    [Fact]
    public void Fnv1a_10000GuiasConsecutivas_CadenasCortas()
    {
        var tabla = new TablaHash<string, int>();
        for (int i = 1; i <= 10_000; i++)
        {
            tabla.Agregar($"GUIA-{i:D6}", i);
        }

        // 10,000 claves en 16,384 cubetas (a = 0.61): con dispersion uniforme la cadena maxima esperada es ~6.
        Assert.Equal(16_384, tabla.CantidadCubetas);
        Assert.True(tabla.LongitudMaximaCadena <= 8, $"Cadena maxima {tabla.LongitudMaximaCadena}");
        Assert.True(tabla.CubetasOcupadas > 7_000, $"Ocupadas {tabla.CubetasOcupadas}");
    }

    [Fact]
    public void MezclaFmix32_ClavesMultiplosDePotenciaDeDos_SeRepartenMejorQueSinMezcla()
    {
        var sinMezcla = new TablaHash<int, int>(funcionDispersion: new DispersionIdentidad());
        var conMezcla = new TablaHash<int, int>(); // DispersionGenerica por defecto
        for (int i = 0; i < 1_000; i++)
        {
            sinMezcla.Agregar(i * 4096, i);
            conMezcla.Agregar(i * 4096, i);
        }

        // Sin mezcla, con 2048 cubetas solo se usan los 11 bits bajos, y todos valen 0: una sola cadena.
        Assert.Equal(1, sinMezcla.CubetasOcupadas);
        Assert.Equal(1_000, sinMezcla.LongitudMaximaCadena);
        Assert.True(conMezcla.CubetasOcupadas > 700, $"Ocupadas con mezcla {conMezcla.CubetasOcupadas}");
        Assert.True(conMezcla.LongitudMaximaCadena <= 7, $"Cadena maxima con mezcla {conMezcla.LongitudMaximaCadena}");
    }
}
