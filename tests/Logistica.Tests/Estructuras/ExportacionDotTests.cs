using Logistica.Estructuras;
using Logistica.Estructuras.NoLineales.Arboles;
using Logistica.Estructuras.NoLineales.Hash;

namespace Logistica.Tests.Estructuras;

public class ExportacionDotTests
{
    [Fact]
    public void Arbol_10_20_30_40_50_25_NodosConFactorYEnlacesIzquierdoDerecho()
    {
        var arbol = new ArbolAvl<int, int>();
        TrazaAvl.Insertar(arbol, new[] { 10, 20, 30, 40, 50, 25 });

        string dot = ExportacionDot.Arbol(arbol, "AVL");

        Assert.StartsWith("digraph \"AVL\" {", dot);
        Assert.Contains("\"30\" [label=\"30(0)\"];", dot);
        Assert.Contains("\"40\" [label=\"40(-1)\"];", dot);
        Assert.Contains("\"30\" -> \"20\";", dot);
        Assert.Contains("\"30\" -> \"40\";", dot);
        Assert.Contains("\"40\" -> \"50\";", dot);
        Assert.Contains("\"40\" -> \"nulo_40_izq\" [style=invis];", dot); // conserva a 50 como hijo DERECHO
        Assert.Equal(5, Ocurrencias(dot, "\" -> \"") - Ocurrencias(dot, "[style=invis]")); // 5 aristas reales en 6 nodos
        Assert.EndsWith("}", dot.TrimEnd());
    }

    [Fact]
    public void Arbol_Vacio_GrafoSinNodos()
    {
        string dot = ExportacionDot.Arbol(new ArbolAvl<int, int>(), "Vacio");

        Assert.Contains("vacio", dot);
        Assert.DoesNotContain("->", dot);
    }

    [Fact]
    public void Cubetas_DoceGuias_DieciseisCubetasYCadenasEnOrden()
    {
        var tabla = new TablaHash<string, string>(8);
        var guias = new string[12];
        for (int i = 0; i < guias.Length; i++)
        {
            guias[i] = $"GUIA-{i + 1:D6}";
        }

        TrazaTablaHash.Insertar(tabla, guias);

        string dot = ExportacionDot.Cubetas(tabla, "Hash");

        Assert.Contains("rankdir=LR", dot);
        for (int i = 0; i < 16; i++)
        {
            Assert.Contains($"<c{i}> {i}", dot);
        }

        Assert.Contains("cubetas:c3 -> \"GUIA-000010\";", dot);
        Assert.Contains("\"GUIA-000010\" -> \"GUIA-000009\";", dot);
        Assert.Equal(12, Ocurrencias(dot, "[label=\"GUIA-"));
    }

    [Fact]
    public void Argumentos_Nulos_Lanzan()
    {
        Assert.Throws<ArgumentNullException>(() => ExportacionDot.Arbol<int, int>(null!, "x"));
        Assert.Throws<ArgumentNullException>(() => ExportacionDot.Cubetas<string, string>(null!, "x"));
    }

    [Fact]
    public void Texto_EscapaComillasYDiagonales()
    {
        Assert.Equal("\"a\\\"b\\\\c\"", ExportacionDot.Texto("a\"b\\c"));
    }

    private static int Ocurrencias(string texto, string buscado)
    {
        int cuenta = 0;
        for (int i = texto.IndexOf(buscado, StringComparison.Ordinal); i >= 0; i = texto.IndexOf(buscado, i + 1, StringComparison.Ordinal))
        {
            cuenta++;
        }

        return cuenta;
    }
}
