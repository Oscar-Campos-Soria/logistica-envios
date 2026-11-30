using System.Numerics;
using System.Text;
using Logistica.Estructuras.NoLineales.Hash;

namespace Logistica.Tests.Estructuras;

public class DispersionTests
{
    /// <summary>FNV-1a de referencia sobre BYTES, independiente de la implementacion bajo prueba.</summary>
    private static uint Fnv1aReferencia(byte[] bytes)
    {
        uint h = 2166136261;
        foreach (byte b in bytes)
        {
            h = unchecked((h ^ b) * 16777619);
        }

        return h;
    }

    [Theory]
    [InlineData("", 0x811C9DC5u)]
    [InlineData("a", 0xE40C292Cu)]
    [InlineData("foobar", 0xBF9CF968u)]
    public void Fnv1aReferencia_VectoresOficiales_Coinciden(string texto, uint esperado)
    {
        // Vectores publicados por los autores de FNV (entrada ASCII de un byte por caracter).
        Assert.Equal(esperado, Fnv1aReferencia(Encoding.ASCII.GetBytes(texto)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("a")]
    [InlineData("GUIA-000001")]
    [InlineData("Monclova, Coahuila")]
    [InlineData("nandu ñandú ÑANDÚ")]
    [InlineData("emoji 📦")]
    public void Fnv1a_CualquierCadena_IgualAReferenciaSobreUtf16LE(string texto)
    {
        var fnv = new DispersionFnv1a();

        Assert.Equal(Fnv1aReferencia(Encoding.Unicode.GetBytes(texto)), fnv.Dispersar(texto));
    }

    [Fact]
    public void Fnv1a_CadenaVacia_DevuelveBaseDeDesplazamiento()
    {
        Assert.Equal(DispersionFnv1a.BaseDesplazamiento, new DispersionFnv1a().Dispersar(""));
    }

    [Fact]
    public void Fnv1a_Constantes_SonLasOficiales()
    {
        Assert.Equal(2166136261u, DispersionFnv1a.BaseDesplazamiento);
        Assert.Equal(16777619u, DispersionFnv1a.PrimoFnv);
    }

    [Fact]
    public void Fnv1a_MismaCadena_MismaDispersion()
    {
        var fnv = new DispersionFnv1a();

        Assert.Equal(fnv.Dispersar("GUIA-000123"), fnv.Dispersar(new string("GUIA-000123".ToCharArray())));
    }

    [Fact]
    public void Fnv1a_CaracteresQueSoloDifierenEnByteAlto_NoColisionan()
    {
        var fnv = new DispersionFnv1a();

        // 'A' = U+0041 y 'Ł' = U+0141 comparten el byte bajo 0x41.
        Assert.NotEqual(fnv.Dispersar("A"), fnv.Dispersar("Ł"));
    }

    [Fact]
    public void Fnv1a_ClaveNula_LanzaArgumentNull()
    {
        Assert.Throws<ArgumentNullException>(() => new DispersionFnv1a().Dispersar(null!));
    }

    [Fact]
    public void MezclaFinal_Cero_DevuelveCero()
    {
        Assert.Equal(0u, DispersionGenerica<int>.MezclaFinal(0));
    }

    [Fact]
    public void MezclaFinal_EsBiyectiva_NoAgregaColisiones()
    {
        var salidas = new HashSet<uint>();
        for (uint i = 0; i < 200_000; i++)
        {
            Assert.True(salidas.Add(DispersionGenerica<int>.MezclaFinal(i)));
        }
    }

    [Fact]
    public void MezclaFinal_CambiarUnBit_CambiaCercaDeLaMitadDeLosBits()
    {
        // Efecto avalancha: en promedio deberian cambiar ~16 de 32 bits.
        long bitsCambiados = 0;
        int pruebas = 0;
        for (uint x = 0; x < 2_000; x++)
        {
            uint h = DispersionGenerica<int>.MezclaFinal(x * 2654435761u);
            for (int bit = 0; bit < 32; bit++)
            {
                uint h2 = DispersionGenerica<int>.MezclaFinal((x * 2654435761u) ^ (1u << bit));
                bitsCambiados += BitOperations.PopCount(h ^ h2);
                pruebas++;
            }
        }

        double promedio = (double)bitsCambiados / pruebas;
        Assert.InRange(promedio, 15.5, 16.5);
    }

    [Fact]
    public void DispersionGenerica_UsaElComparadorDeIgualdad()
    {
        var dispersion = new DispersionGenerica<string>(StringComparer.OrdinalIgnoreCase);

        Assert.Equal(dispersion.Dispersar("guia-1"), dispersion.Dispersar("GUIA-1"));
    }

    [Fact]
    public void DispersionGenerica_ClaveNula_LanzaArgumentNull()
    {
        Assert.Throws<ArgumentNullException>(() => new DispersionGenerica<string>().Dispersar(null!));
    }
}
