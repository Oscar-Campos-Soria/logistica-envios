using Logistica.Estructuras.Lineales;

namespace Logistica.Tests.Estructuras;

public class ArregloDinamicoTests
{
    private static ArregloDinamico<int> CrearCon(params int[] valores)
    {
        var arreglo = new ArregloDinamico<int>();
        foreach (int v in valores)
        {
            arreglo.Agregar(v);
        }

        return arreglo;
    }

    [Fact]
    public void Constructor_SinArgumentos_VacioConCapacidadCuatro()
    {
        var arreglo = new ArregloDinamico<int>();

        Assert.Equal(0, arreglo.Contar);
        Assert.True(arreglo.EstaVacia);
        Assert.Equal(4, arreglo.Capacidad);
        Assert.Empty(arreglo.ACopiaArreglo());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_CapacidadNoPositiva_LanzaArgumentOutOfRange(int capacidad)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ArregloDinamico<int>(capacidad));
    }

    [Fact]
    public void Agregar_UnElemento_IndexadorCeroLoDevuelve()
    {
        var arreglo = CrearCon(42);

        Assert.Equal(1, arreglo.Contar);
        Assert.False(arreglo.EstaVacia);
        Assert.Equal(42, arreglo[0]);
    }

    [Fact]
    public void Agregar_QuintoElemento_DuplicaCapacidadAOcho()
    {
        var arreglo = CrearCon(1, 2, 3, 4);
        Assert.Equal(4, arreglo.Capacidad);

        arreglo.Agregar(5);

        Assert.Equal(8, arreglo.Capacidad);
        Assert.Equal(new[] { 1, 2, 3, 4, 5 }, arreglo.ACopiaArreglo());
    }

    [Fact]
    public void Agregar_1000Elementos_CapacidadSuficienteYOrdenConservado()
    {
        var arreglo = new ArregloDinamico<int>();
        for (int i = 0; i < 1000; i++)
        {
            arreglo.Agregar(i);
        }

        Assert.Equal(1000, arreglo.Contar);
        Assert.True(arreglo.Capacidad >= 1000);
        Assert.Equal(1024, arreglo.Capacidad); // 4 * 2^8: crecimiento por duplicacion
        for (int i = 0; i < 1000; i++)
        {
            Assert.Equal(i, arreglo[i]);
        }
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(3)] // == Contar
    [InlineData(int.MaxValue)]
    public void Indexador_IndiceFueraDeRango_LanzaArgumentOutOfRange(int indice)
    {
        var arreglo = CrearCon(1, 2, 3);

        Assert.Throws<ArgumentOutOfRangeException>(() => arreglo[indice]);
        Assert.Throws<ArgumentOutOfRangeException>(() => arreglo[indice] = 9);
    }

    [Fact]
    public void Indexador_ArregloVacio_IndiceCeroLanza()
    {
        var arreglo = new ArregloDinamico<string>();

        Assert.Throws<ArgumentOutOfRangeException>(() => arreglo[0]);
    }

    [Fact]
    public void Indexador_CasillaReservadaPeroNoUsada_Lanza()
    {
        var arreglo = CrearCon(1); // capacidad 4, Contar 1

        Assert.Throws<ArgumentOutOfRangeException>(() => arreglo[1]);
    }

    [Fact]
    public void Indexador_Asignar_ReemplazaValor()
    {
        var arreglo = CrearCon(1, 2, 3);

        arreglo[1] = 20;

        Assert.Equal(new[] { 1, 20, 3 }, arreglo.ACopiaArreglo());
    }

    [Fact]
    public void InsertarEn_Inicio_DesplazaElementos()
    {
        var arreglo = CrearCon(2, 3);

        arreglo.InsertarEn(0, 1);

        Assert.Equal(new[] { 1, 2, 3 }, arreglo.ACopiaArreglo());
    }

    [Fact]
    public void InsertarEn_Medio_DesplazaElementos()
    {
        var arreglo = CrearCon(1, 3);

        arreglo.InsertarEn(1, 2);

        Assert.Equal(new[] { 1, 2, 3 }, arreglo.ACopiaArreglo());
    }

    [Fact]
    public void InsertarEn_IndiceIgualAContar_AgregaAlFinal()
    {
        var arreglo = CrearCon(1, 2);

        arreglo.InsertarEn(2, 3);

        Assert.Equal(new[] { 1, 2, 3 }, arreglo.ACopiaArreglo());
    }

    [Fact]
    public void InsertarEn_ArregloLleno_CreceYConservaOrden()
    {
        var arreglo = CrearCon(1, 2, 4, 5);

        arreglo.InsertarEn(2, 3);

        Assert.Equal(8, arreglo.Capacidad);
        Assert.Equal(new[] { 1, 2, 3, 4, 5 }, arreglo.ACopiaArreglo());
    }

    [Fact]
    public void InsertarEn_ArregloVacioEnCero_Inserta()
    {
        var arreglo = new ArregloDinamico<int>();

        arreglo.InsertarEn(0, 7);

        Assert.Equal(new[] { 7 }, arreglo.ACopiaArreglo());
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(3)] // Contar + 1
    public void InsertarEn_IndiceFueraDeRango_LanzaYNoModifica(int indice)
    {
        var arreglo = CrearCon(1, 2);

        Assert.Throws<ArgumentOutOfRangeException>(() => arreglo.InsertarEn(indice, 9));
        Assert.Equal(new[] { 1, 2 }, arreglo.ACopiaArreglo());
    }

    [Fact]
    public void EliminarEn_Medio_DevuelveElementoYDesplaza()
    {
        var arreglo = CrearCon(1, 2, 3);

        int eliminado = arreglo.EliminarEn(1);

        Assert.Equal(2, eliminado);
        Assert.Equal(new[] { 1, 3 }, arreglo.ACopiaArreglo());
    }

    [Fact]
    public void EliminarEn_PrimeroYUltimo_Funciona()
    {
        var arreglo = CrearCon(1, 2, 3);

        Assert.Equal(1, arreglo.EliminarEn(0));
        Assert.Equal(3, arreglo.EliminarEn(arreglo.Contar - 1));
        Assert.Equal(new[] { 2 }, arreglo.ACopiaArreglo());
    }

    [Fact]
    public void EliminarEn_UnicoElemento_QuedaVacio()
    {
        var arreglo = CrearCon(5);

        arreglo.EliminarEn(0);

        Assert.True(arreglo.EstaVacia);
        Assert.Throws<ArgumentOutOfRangeException>(() => arreglo[0]);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(2)] // == Contar
    public void EliminarEn_IndiceFueraDeRango_Lanza(int indice)
    {
        var arreglo = CrearCon(1, 2);

        Assert.Throws<ArgumentOutOfRangeException>(() => arreglo.EliminarEn(indice));
        Assert.Equal(2, arreglo.Contar);
    }

    [Fact]
    public void EliminarEn_ArregloVacio_Lanza()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ArregloDinamico<int>().EliminarEn(0));
    }

    [Fact]
    public void Limpiar_ConElementos_ContarCeroYCapacidadConservada()
    {
        var arreglo = CrearCon(1, 2, 3, 4, 5);

        arreglo.Limpiar();

        Assert.Equal(0, arreglo.Contar);
        Assert.Equal(8, arreglo.Capacidad);
        arreglo.Agregar(9);
        Assert.Equal(new[] { 9 }, arreglo.ACopiaArreglo());
    }

    [Fact]
    public void ACopiaArreglo_DevuelveTamanoExactoYCopiaIndependiente()
    {
        var arreglo = CrearCon(1, 2, 3); // capacidad 4

        int[] copia = arreglo.ACopiaArreglo();
        copia[0] = 99;

        Assert.Equal(3, copia.Length);
        Assert.Equal(1, arreglo[0]);
    }

    [Fact]
    public void Foreach_RecorreEnOrdenDeIndice()
    {
        var arreglo = CrearCon(3, 1, 2);
        var recorrido = new List<int>();

        foreach (int v in arreglo)
        {
            recorrido.Add(v);
        }

        Assert.Equal(new[] { 3, 1, 2 }, recorrido);
    }

    [Fact]
    public void Foreach_ArregloVacio_NoIteraNada()
    {
        Assert.Empty(new ArregloDinamico<int>());
    }

    [Fact]
    public void Foreach_AgregarDuranteRecorrido_LanzaInvalidOperation()
    {
        var arreglo = CrearCon(1, 2, 3);

        Assert.Throws<InvalidOperationException>(() =>
        {
            foreach (int v in arreglo)
            {
                arreglo.Agregar(v);
            }
        });
    }

    [Fact]
    public void Foreach_EliminarDuranteRecorrido_LanzaInvalidOperation()
    {
        var arreglo = CrearCon(1, 2, 3);

        Assert.Throws<InvalidOperationException>(() =>
        {
            foreach (int _ in arreglo)
            {
                arreglo.EliminarEn(0);
            }
        });
    }

    [Fact]
    public void Foreach_AsignarConIndexadorDuranteRecorrido_LanzaInvalidOperation()
    {
        var arreglo = CrearCon(1, 2, 3);

        Assert.Throws<InvalidOperationException>(() =>
        {
            foreach (int _ in arreglo)
            {
                arreglo[0] = 0;
            }
        });
    }

    [Fact]
    public void Foreach_ModificarEnUltimoElemento_TambienLanza()
    {
        var arreglo = CrearCon(1, 2);

        Assert.Throws<InvalidOperationException>(() =>
        {
            foreach (int v in arreglo)
            {
                if (v == 2)
                {
                    arreglo.Agregar(3);
                }
            }
        });
    }
}
