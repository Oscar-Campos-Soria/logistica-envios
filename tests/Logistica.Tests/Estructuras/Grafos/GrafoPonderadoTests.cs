using Logistica.Estructuras.Excepciones;
using Logistica.Estructuras.NoLineales.Grafos;

namespace Logistica.Tests.Estructuras.Grafos;

public class GrafoPonderadoTests
{
    private static GrafoPonderado<string> ConVertices(params string[] vertices)
    {
        var grafo = new GrafoPonderado<string>();
        foreach (string v in vertices)
        {
            grafo.AgregarVertice(v);
        }

        return grafo;
    }

    // ---------------- Vertices ----------------

    [Fact]
    public void Nuevo_SinVertices_ContadoresEnCero()
    {
        var grafo = new GrafoPonderado<string>();

        Assert.Equal(0, grafo.CantidadVertices);
        Assert.Equal(0, grafo.CantidadAristas);
        Assert.Empty(grafo.Vertices());
        double[,] matriz = grafo.ExportarMatrizAdyacencia();
        Assert.Equal(0, matriz.GetLength(0));
        Assert.Equal(0, matriz.GetLength(1));
    }

    [Fact]
    public void AgregarVertice_Varios_ContieneYConservaOrdenDeInsercion()
    {
        GrafoPonderado<string> grafo = ConVertices("CEDIS", "Almacen-Norte", "Cliente-7");

        Assert.Equal(3, grafo.CantidadVertices);
        Assert.True(grafo.ContieneVertice("Almacen-Norte"));
        Assert.False(grafo.ContieneVertice("Almacen-Sur"));
        Assert.Equal(new[] { "CEDIS", "Almacen-Norte", "Cliente-7" }, grafo.Vertices());
    }

    [Fact]
    public void AgregarVertice_Duplicado_LanzaClaveDuplicadaYNoModifica()
    {
        GrafoPonderado<string> grafo = ConVertices("A");

        Assert.Throws<ClaveDuplicadaException>(() => grafo.AgregarVertice("A"));
        Assert.Equal(1, grafo.CantidadVertices);
    }

    [Fact]
    public void AgregarVertice_Nulo_LanzaArgumentNull()
    {
        Assert.Throws<ArgumentNullException>(() => new GrafoPonderado<string>().AgregarVertice(null!));
    }

    [Fact]
    public void ComparadorDeIgualdad_SinDistinguirMayusculas_TrataComoMismoVertice()
    {
        var grafo = new GrafoPonderado<string>(StringComparer.OrdinalIgnoreCase);
        grafo.AgregarVertice("Monclova");

        Assert.True(grafo.ContieneVertice("MONCLOVA"));
        Assert.Throws<ClaveDuplicadaException>(() => grafo.AgregarVertice("monclova"));
    }

    // ---------------- Aristas ----------------

    [Fact]
    public void AgregarArista_Nueva_ExisteConSuPesoYEsDirigida()
    {
        GrafoPonderado<string> grafo = ConVertices("A", "B");

        grafo.AgregarArista("A", "B", 12.5);

        Assert.Equal(1, grafo.CantidadAristas);
        Assert.True(grafo.ExisteArista("A", "B"));
        Assert.False(grafo.ExisteArista("B", "A")); // dirigido
        Assert.Equal(12.5, grafo.ObtenerPeso("A", "B"));
        Assert.Equal(new[] { "B" }, grafo.Vecinos("A"));
        Assert.Empty(grafo.Vecinos("B"));
    }

    [Fact]
    public void Vecinos_VariasAristas_EnOrdenDeInsercion()
    {
        GrafoPonderado<string> grafo = ConVertices("A", "B", "C", "D");
        grafo.AgregarArista("A", "D", 1);
        grafo.AgregarArista("A", "B", 2);
        grafo.AgregarArista("A", "C", 3);

        Assert.Equal(new[] { "D", "B", "C" }, grafo.Vecinos("A"));
    }

    [Fact]
    public void AgregarArista_PesoCero_SePermite()
    {
        GrafoPonderado<string> grafo = ConVertices("A", "B");

        grafo.AgregarArista("A", "B", 0);

        Assert.Equal(0, grafo.ObtenerPeso("A", "B"));
    }

    [Theory]
    [InlineData(-1.0)]
    [InlineData(-0.0001)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void AgregarArista_PesoInvalido_LanzaArgumentOutOfRangeYNoModifica(double peso)
    {
        GrafoPonderado<string> grafo = ConVertices("A", "B");

        Assert.Throws<ArgumentOutOfRangeException>(() => grafo.AgregarArista("A", "B", peso));
        Assert.Throws<ArgumentOutOfRangeException>(() => grafo.AgregarAristaBidireccional("A", "B", peso));
        Assert.Equal(0, grafo.CantidadAristas);
    }

    [Fact]
    public void AgregarArista_VerticeInexistente_LanzaClaveNoEncontrada()
    {
        GrafoPonderado<string> grafo = ConVertices("A");

        Assert.Throws<ClaveNoEncontradaException>(() => grafo.AgregarArista("A", "X", 1));
        Assert.Throws<ClaveNoEncontradaException>(() => grafo.AgregarArista("X", "A", 1));
        Assert.Equal(0, grafo.CantidadAristas);
    }

    [Fact]
    public void ConsultasDeArista_VerticeInexistente_LanzanClaveNoEncontrada()
    {
        GrafoPonderado<string> grafo = ConVertices("A");

        Assert.Throws<ClaveNoEncontradaException>(() => grafo.ExisteArista("A", "X"));
        Assert.Throws<ClaveNoEncontradaException>(() => grafo.ObtenerPeso("X", "A"));
        Assert.Throws<ClaveNoEncontradaException>(() => grafo.EliminarArista("A", "X"));
        Assert.Throws<ClaveNoEncontradaException>(() => grafo.Vecinos("X"));
    }

    [Fact]
    public void ObtenerPeso_AristaInexistente_LanzaClaveNoEncontrada()
    {
        GrafoPonderado<string> grafo = ConVertices("A", "B");

        Assert.Throws<ClaveNoEncontradaException>(() => grafo.ObtenerPeso("A", "B"));
    }

    [Fact]
    public void AgregarArista_Paralela_ReemplazaElPesoSinDuplicar()
    {
        GrafoPonderado<string> grafo = ConVertices("A", "B");
        grafo.AgregarArista("A", "B", 10);

        grafo.AgregarArista("A", "B", 4); // p. ej. el tramo se actualizo por trafico

        Assert.Equal(1, grafo.CantidadAristas);
        Assert.Equal(4, grafo.ObtenerPeso("A", "B"));
        Assert.Equal(new[] { "B" }, grafo.Vecinos("A"));
    }

    [Fact]
    public void AgregarArista_Bucle_SePermiteYCuentaUnaArista()
    {
        GrafoPonderado<string> grafo = ConVertices("A");

        grafo.AgregarArista("A", "A", 3);

        Assert.Equal(1, grafo.CantidadAristas);
        Assert.True(grafo.ExisteArista("A", "A"));
        Assert.Equal(3, grafo.ObtenerPeso("A", "A"));
        Assert.Equal(new[] { "A" }, grafo.Vecinos("A"));
        Assert.Equal(0, grafo.ExportarMatrizAdyacencia()[0, 0]); // la diagonal siempre es 0
    }

    [Fact]
    public void AgregarAristaBidireccional_CreaDosAristasConElMismoPeso()
    {
        GrafoPonderado<string> grafo = ConVertices("A", "B");

        grafo.AgregarAristaBidireccional("A", "B", 7);

        Assert.Equal(2, grafo.CantidadAristas);
        Assert.Equal(7, grafo.ObtenerPeso("A", "B"));
        Assert.Equal(7, grafo.ObtenerPeso("B", "A"));
    }

    [Fact]
    public void AgregarAristaBidireccional_MismoVertice_UnSoloBucle()
    {
        GrafoPonderado<string> grafo = ConVertices("A");

        grafo.AgregarAristaBidireccional("A", "A", 1);

        Assert.Equal(1, grafo.CantidadAristas);
    }

    [Fact]
    public void AgregarAristaBidireccional_ExtremoInexistente_NoAgregaMediaCalle()
    {
        GrafoPonderado<string> grafo = ConVertices("A");

        Assert.Throws<ClaveNoEncontradaException>(() => grafo.AgregarAristaBidireccional("A", "X", 1));
        Assert.Equal(0, grafo.CantidadAristas);
    }

    [Fact]
    public void AgregarAristaBidireccional_SobreAristaExistente_ReemplazaAmbas()
    {
        GrafoPonderado<string> grafo = ConVertices("A", "B");
        grafo.AgregarArista("A", "B", 10);

        grafo.AgregarAristaBidireccional("A", "B", 2);

        Assert.Equal(2, grafo.CantidadAristas);
        Assert.Equal(2, grafo.ObtenerPeso("A", "B"));
        Assert.Equal(2, grafo.ObtenerPeso("B", "A"));
    }

    [Fact]
    public void EliminarArista_Existente_DevuelveTrueYYaNoExiste()
    {
        GrafoPonderado<string> grafo = ConVertices("A", "B", "C");
        grafo.AgregarArista("A", "B", 1);
        grafo.AgregarArista("A", "C", 2);

        Assert.True(grafo.EliminarArista("A", "B"));

        Assert.Equal(1, grafo.CantidadAristas);
        Assert.False(grafo.ExisteArista("A", "B"));
        Assert.Throws<ClaveNoEncontradaException>(() => grafo.ObtenerPeso("A", "B"));
        Assert.Equal(new[] { "C" }, grafo.Vecinos("A"));
    }

    [Fact]
    public void EliminarArista_Inexistente_DevuelveFalse()
    {
        GrafoPonderado<string> grafo = ConVertices("A", "B");
        grafo.AgregarArista("B", "A", 1);

        Assert.False(grafo.EliminarArista("A", "B")); // solo existe la direccion contraria
        Assert.Equal(1, grafo.CantidadAristas);
    }

    [Fact]
    public void EliminarArista_UnSentidoDeCalleDoble_ConservaElOtro()
    {
        GrafoPonderado<string> grafo = ConVertices("A", "B");
        grafo.AgregarAristaBidireccional("A", "B", 5);

        Assert.True(grafo.EliminarArista("A", "B"));

        Assert.True(grafo.ExisteArista("B", "A"));
        Assert.Equal(1, grafo.CantidadAristas);
    }

    // ---------------- Matriz de adyacencia ----------------

    [Fact]
    public void ExportarMatrizAdyacencia_GrafoDeCuatroNodos_MatrizExacta()
    {
        GrafoPonderado<string> grafo = ConVertices("A", "B", "C", "D");
        grafo.AgregarArista("A", "B", 4);
        grafo.AgregarArista("A", "C", 1);
        grafo.AgregarArista("C", "B", 2);
        grafo.AgregarAristaBidireccional("B", "D", 5);
        grafo.AgregarArista("D", "D", 9); // bucle: no aparece en la diagonal

        double[,] m = grafo.ExportarMatrizAdyacencia();
        double inf = double.PositiveInfinity;
        double[,] esperada =
        {
            //   A    B    C    D
            { 0,   4,   1,   inf }, // A
            { inf, 0,   inf, 5 },   // B
            { inf, 2,   0,   inf }, // C
            { inf, 5,   inf, 0 },   // D
        };

        Assert.Equal(4, m.GetLength(0));
        Assert.Equal(4, m.GetLength(1));
        for (int i = 0; i < 4; i++)
        {
            for (int j = 0; j < 4; j++)
            {
                Assert.True(esperada[i, j].Equals(m[i, j]), $"m[{i},{j}] = {m[i, j]}, se esperaba {esperada[i, j]}");
            }
        }
    }
}
