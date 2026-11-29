using Logistica.Estructuras.Contratos;
using Logistica.Estructuras.Excepciones;
using Logistica.Estructuras.Lineales;

namespace Logistica.Tests.Estructuras;

public class PilaTests
{
    [Fact]
    public void Nueva_SinElementos_EstaVacia()
    {
        var pila = new Pila<int>();

        Assert.True(pila.EstaVacia);
        Assert.Equal(0, pila.Contar);
        Assert.Null(pila.CapacidadMaxima);
        Assert.Empty(pila);
    }

    [Fact]
    public void Desapilar_PilaVacia_LanzaEstructuraVacia()
    {
        Assert.Throws<EstructuraVaciaException>(() => new Pila<int>().Desapilar());
    }

    [Fact]
    public void VerCima_PilaVacia_LanzaEstructuraVacia()
    {
        Assert.Throws<EstructuraVaciaException>(() => new Pila<int>().VerCima());
    }

    [Fact]
    public void Desapilar_TrasVaciarla_LanzaEstructuraVacia()
    {
        var pila = new Pila<int>();
        pila.Apilar(1);
        pila.Desapilar();

        Assert.Throws<EstructuraVaciaException>(() => pila.Desapilar());
        Assert.True(pila.EstaVacia);
    }

    [Fact]
    public void Apilar_UnElemento_VerCimaLoDevuelveSinRetirarlo()
    {
        var pila = new Pila<string>();
        pila.Apilar("a");

        Assert.Equal("a", pila.VerCima());
        Assert.Equal("a", pila.VerCima());
        Assert.Equal(1, pila.Contar);
    }

    [Fact]
    public void Desapilar_VariosElementos_OrdenLifo()
    {
        IPila<int> pila = new Pila<int>();
        pila.Apilar(1);
        pila.Apilar(2);
        pila.Apilar(3);

        Assert.Equal(3, pila.Desapilar());
        Assert.Equal(2, pila.Desapilar());
        Assert.Equal(1, pila.Desapilar());
        Assert.True(pila.EstaVacia);
    }

    [Fact]
    public void Apilar_HastaCapacidadMaxima_Permitido()
    {
        var pila = new Pila<int>(3);
        pila.Apilar(1);
        pila.Apilar(2);
        pila.Apilar(3);

        Assert.Equal(3, pila.Contar);
        Assert.Equal(3, pila.CapacidadMaxima);
    }

    [Fact]
    public void Apilar_SuperandoCapacidadMaxima_LanzaDesbordamientoYNoModifica()
    {
        var pila = new Pila<int>(2);
        pila.Apilar(1);
        pila.Apilar(2);

        Assert.Throws<DesbordamientoException>(() => pila.Apilar(3));
        Assert.Equal(2, pila.Contar);
        Assert.Equal(2, pila.VerCima());
    }

    [Fact]
    public void Apilar_TrasDesapilarEnPilaLlena_VuelveAPermitir()
    {
        var pila = new Pila<int>(1);
        pila.Apilar(1);
        pila.Desapilar();

        pila.Apilar(2);

        Assert.Equal(2, pila.VerCima());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Constructor_CapacidadNoPositiva_LanzaArgumentOutOfRange(int capacidad)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Pila<int>(capacidad));
    }

    [Fact]
    public void Foreach_RecorreDeCimaAFondo()
    {
        var pila = new Pila<int>();
        pila.Apilar(1);
        pila.Apilar(2);
        pila.Apilar(3);

        Assert.Equal(new[] { 3, 2, 1 }, pila);
        Assert.Equal(3, pila.Contar); // recorrer no retira
    }

    [Fact]
    public void Foreach_ApilarDuranteRecorrido_LanzaInvalidOperation()
    {
        var pila = new Pila<int>();
        pila.Apilar(1);
        pila.Apilar(2);

        Assert.Throws<InvalidOperationException>(() =>
        {
            foreach (int v in pila)
            {
                pila.Apilar(v);
            }
        });
    }

    [Fact]
    public void Foreach_DesapilarDuranteRecorrido_LanzaInvalidOperation()
    {
        var pila = new Pila<int>();
        pila.Apilar(1);
        pila.Apilar(2);

        Assert.Throws<InvalidOperationException>(() =>
        {
            foreach (int _ in pila)
            {
                pila.Desapilar();
            }
        });
    }

    [Fact]
    public void Limpiar_ConElementos_QuedaVaciaYReutilizable()
    {
        var pila = new Pila<int>(2);
        pila.Apilar(1);
        pila.Apilar(2);

        pila.Limpiar();

        Assert.True(pila.EstaVacia);
        Assert.Throws<EstructuraVaciaException>(() => pila.VerCima());
        pila.Apilar(3);
        pila.Apilar(4); // la capacidad maxima se vuelve a contar desde cero
        Assert.Equal(4, pila.VerCima());
    }

    [Fact]
    public void ApilarYDesapilar_10000Elementos_OrdenLifoCompleto()
    {
        var pila = new Pila<int>();
        for (int i = 0; i < 10_000; i++)
        {
            pila.Apilar(i);
        }

        for (int i = 9_999; i >= 0; i--)
        {
            Assert.Equal(i, pila.Desapilar());
        }

        Assert.True(pila.EstaVacia);
    }

    [Fact]
    public void Apilar_ValorNulo_SePermiteYSeRecupera()
    {
        var pila = new Pila<string?>();
        pila.Apilar(null);

        Assert.Null(pila.Desapilar());
    }
}
