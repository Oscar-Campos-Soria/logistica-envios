using Logistica.Estructuras.Excepciones;
using Logistica.Estructuras.NoLineales.Arboles;

namespace Logistica.Tests.Estructuras;

public class ArbolBinarioBusquedaTests
{
    private const int SemillaFija = 20261129;

    private static ArbolBinarioBusqueda<int, string> CrearCon(params int[] claves)
    {
        var arbol = new ArbolBinarioBusqueda<int, string>();
        foreach (int c in claves)
        {
            arbol.Agregar(c, $"v{c}");
        }

        arbol.ValidarInvariantes();
        return arbol;
    }

    [Fact]
    public void Altura_VacioUnNodoYCompleto()
    {
        Assert.Equal(0, new ArbolBinarioBusqueda<int, int>().Altura);
        Assert.Equal(1, CrearCon(1).Altura);
        Assert.Equal(3, CrearCon(4, 2, 6, 1, 3, 5, 7).Altura);
    }

    [Fact]
    public void Agregar_ClavesConsecutivas_DegeneraEnListaDeAlturaN()
    {
        // Este es el escenario que justifica el AVL: guias consecutivas.
        var arbol = new ArbolBinarioBusqueda<int, int>();
        for (int i = 1; i <= 10_000; i++)
        {
            arbol.Agregar(i, i);
        }

        // Altura y recorridos iterativos: 10,000 niveles sin StackOverflowException.
        Assert.Equal(10_000, arbol.Altura);
        Assert.Equal(10_000, arbol[10_000]);
        Assert.Equal(Enumerable.Range(1, 10_000).ToArray(), arbol.Claves());
        arbol.ValidarInvariantes();
        Assert.True(arbol.Eliminar(10_000));
        Assert.True(arbol.Eliminar(1));
        Assert.Equal(9_998, arbol.Altura);
    }

    [Fact]
    public void Agregar_MismasClavesConsecutivas_AvlMuchoMasBajo()
    {
        var abb = new ArbolBinarioBusqueda<int, int>();
        var avl = new ArbolAvl<int, int>();
        for (int i = 1; i <= 2_000; i++)
        {
            abb.Agregar(i, i);
            avl.Agregar(i, i);
        }

        Assert.Equal(2_000, abb.Altura);
        Assert.True(avl.Altura <= 12, $"Altura AVL {avl.Altura}");
    }

    [Fact]
    public void Agregar_ClavesAleatorias_AlturaLogaritmicaEnPromedio()
    {
        var azar = new Random(SemillaFija);
        var arbol = new ArbolBinarioBusqueda<int, int>();
        while (arbol.Contar < 10_000)
        {
            arbol[azar.Next()] = 0;
        }

        // Altura esperada de un ABB aleatorio: ~4.31 ln n = ~40 para n = 10,000 (lejos de 10,000).
        Assert.InRange(arbol.Altura, 14, 60);
        arbol.ValidarInvariantes();
    }

    [Fact]
    public void Eliminar_Hoja_SeQuita()
    {
        ArbolBinarioBusqueda<int, string> arbol = CrearCon(2, 1, 3);

        Assert.True(arbol.Eliminar(3));

        Assert.Equal(new[] { 1, 2 }, arbol.Claves());
        Assert.Equal(2, arbol.Altura);
        arbol.ValidarInvariantes();
    }

    [Fact]
    public void Eliminar_NodoConUnHijo_ElHijoSube()
    {
        ArbolBinarioBusqueda<int, string> arbol = CrearCon(5, 3, 1); // 3 solo tiene hijo izquierdo

        Assert.True(arbol.Eliminar(3));

        Assert.Equal(new[] { 1, 5 }, arbol.Claves());
        Assert.Equal(2, arbol.Altura);
        arbol.ValidarInvariantes();
    }

    [Fact]
    public void Eliminar_DosHijosSucesorEsHijoDerechoDirecto_Funciona()
    {
        ArbolBinarioBusqueda<int, string> arbol = CrearCon(5, 3, 8, 9);

        Assert.True(arbol.Eliminar(5)); // sucesor 8 = hijo derecho directo

        Assert.Equal(new[] { 3, 8, 9 }, arbol.Claves());
        Assert.Equal("v8", arbol[8]);
        arbol.ValidarInvariantes();
    }

    [Fact]
    public void Eliminar_DosHijosSucesorProfundo_Funciona()
    {
        ArbolBinarioBusqueda<int, string> arbol = CrearCon(5, 3, 10, 7, 12, 6, 8);

        Assert.True(arbol.Eliminar(5)); // sucesor 6, hoja izquierda de 7

        Assert.Equal(new[] { 3, 6, 7, 8, 10, 12 }, arbol.Claves());
        Assert.Equal("v6", arbol[6]);
        arbol.ValidarInvariantes();
    }

    [Fact]
    public void Eliminar_RaizConUnHijo_CambiaLaRaiz()
    {
        ArbolBinarioBusqueda<int, string> arbol = CrearCon(1, 2, 3);

        Assert.True(arbol.Eliminar(1));

        Assert.Equal(new[] { 2, 3 }, arbol.Claves());
        Assert.Equal(2, arbol.Minimo());
    }

    [Fact]
    public void MinimoYMaximo_ArbolVacio_LanzanEstructuraVacia()
    {
        var arbol = new ArbolBinarioBusqueda<int, int>();

        Assert.Throws<EstructuraVaciaException>(() => arbol.Minimo());
        Assert.Throws<EstructuraVaciaException>(() => arbol.Maximo());
    }

    [Fact]
    public void MinimoYMaximo_ConElementos_DevuelvenExtremos()
    {
        ArbolBinarioBusqueda<int, string> arbol = CrearCon(50, 20, 80, 10, 90);

        Assert.Equal(10, arbol.Minimo());
        Assert.Equal(90, arbol.Maximo());
    }

    [Fact]
    public void Propiedad_OperacionesAleatorias_InvariantesSiempreValidas()
    {
        var arbol = new ArbolBinarioBusqueda<int, int>();
        var oraculo = new SortedSet<int>();
        var azar = new Random(SemillaFija);
        for (int paso = 0; paso < 3_000; paso++)
        {
            int clave = azar.Next(300);
            if (azar.Next(2) == 0)
            {
                arbol[clave] = paso;
                oraculo.Add(clave);
            }
            else
            {
                Assert.Equal(oraculo.Remove(clave), arbol.Eliminar(clave));
            }

            arbol.ValidarInvariantes();
        }

        Assert.Equal(oraculo.ToArray(), arbol.Claves());
    }
}
