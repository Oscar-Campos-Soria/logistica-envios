using Logistica.Estructuras.Excepciones;
using Logistica.Estructuras.NoLineales.Arboles;

namespace Logistica.Tests.Estructuras;

public class ArbolAvlTests
{
    private const int SemillaFija = 20261129;

    private static ArbolAvl<int, string> CrearCon(params int[] claves)
    {
        var arbol = new ArbolAvl<int, string>();
        foreach (int c in claves)
        {
            arbol.Agregar(c, $"v{c}");
        }

        arbol.ValidarInvariantes();
        return arbol;
    }

    /// <summary>Cota teorica de la altura de un AVL: h &lt;= 1.44 * log2(n + 2).</summary>
    private static void AssertAlturaAvl(int altura, int n)
    {
        double cota = 1.44 * Math.Log2(n + 2);
        Assert.True(altura <= cota, $"Altura {altura} supera la cota 1.44*log2({n}+2) = {cota:F2}");
    }

    /// <summary>Comparador que cuenta cuantas comparaciones se hicieron.</summary>
    private sealed class ComparadorContador : IComparer<int>
    {
        public long Comparaciones { get; set; }

        public int Compare(int x, int y)
        {
            Comparaciones++;
            return x.CompareTo(y);
        }
    }

    /// <summary>Comparador cuyo sentido se puede invertir despues de insertar (para corromper el orden a proposito).</summary>
    private sealed class ComparadorConmutable : IComparer<int>
    {
        public bool Invertido { get; set; }

        public int Compare(int x, int y) => Invertido ? y.CompareTo(x) : x.CompareTo(y);
    }

    // ---------------- Las 4 rotaciones en insercion ----------------

    [Theory]
    [InlineData(new[] { 3, 2, 1 })] // II: rotacion simple a la derecha
    [InlineData(new[] { 1, 2, 3 })] // DD: rotacion simple a la izquierda
    [InlineData(new[] { 3, 1, 2 })] // ID: doble (izquierda sobre el hijo, derecha sobre el nodo)
    [InlineData(new[] { 1, 3, 2 })] // DI: doble (derecha sobre el hijo, izquierda sobre el nodo)
    public void Agregar_TresClavesQueDesbalancean_RotaYQuedaRaiz2(int[] orden)
    {
        ArbolAvl<int, string> arbol = CrearCon(orden);

        Assert.Equal(new[] { 2, 1, 3 }, arbol.RecorridoPreorden());
        Assert.Equal(2, arbol.Altura);
    }

    [Fact]
    public void Agregar_RotacionEnSubarbol_ReenlazaConElPadre()
    {
        // 5,3,8,1 y luego 0: el desbalance aparece en el nodo 3 (no en la raiz): caso II local.
        ArbolAvl<int, string> arbol = CrearCon(5, 3, 8, 1, 0);

        Assert.Equal(new[] { 5, 1, 0, 3, 8 }, arbol.RecorridoPreorden());
        Assert.Equal(3, arbol.Altura);
    }

    // ---------------- Eliminacion: 3 casos y rebalanceo ----------------

    [Fact]
    public void Eliminar_Hoja_SeQuita()
    {
        ArbolAvl<int, string> arbol = CrearCon(2, 1, 3);

        Assert.True(arbol.Eliminar(1));

        Assert.Equal(new[] { 2, 3 }, arbol.RecorridoPreorden());
        arbol.ValidarInvariantes();
    }

    [Fact]
    public void Eliminar_NodoConUnHijo_ElHijoSube()
    {
        ArbolAvl<int, string> arbol = CrearCon(2, 1, 3, 4); // 3 tiene solo hijo derecho 4

        Assert.True(arbol.Eliminar(3));

        Assert.Equal(new[] { 2, 1, 4 }, arbol.RecorridoPreorden());
        arbol.ValidarInvariantes();
    }

    [Fact]
    public void Eliminar_NodoConDosHijos_LoReemplazaElSucesorInorden()
    {
        ArbolAvl<int, string> arbol = CrearCon(4, 2, 6, 1, 3, 5, 7);

        Assert.True(arbol.Eliminar(4)); // sucesor inorden = 5

        Assert.Equal(new[] { 5, 2, 1, 3, 6, 7 }, arbol.RecorridoPreorden());
        Assert.Equal("v5", arbol[5]);
        Assert.False(arbol.Contiene(4));
        arbol.ValidarInvariantes();
    }

    [Fact]
    public void Eliminar_DosHijosConSucesorProfundo_ConservaValores()
    {
        // Forma: 4(2(1,3), 8(6(5,7), 9)). El sucesor de 4 es 5: hoja dos niveles abajo de 8.
        ArbolAvl<int, string> arbol = CrearCon(4, 2, 8, 1, 3, 6, 9, 5, 7);
        Assert.Equal(new[] { 4, 2, 1, 3, 8, 6, 5, 7, 9 }, arbol.RecorridoPreorden());

        Assert.True(arbol.Eliminar(4));

        Assert.Equal(new[] { 1, 2, 3, 5, 6, 7, 8, 9 }, arbol.RecorridoInorden());
        Assert.Equal(5, arbol.RecorridoPreorden()[0]);
        Assert.Equal("v5", arbol[5]);
        arbol.ValidarInvariantes();
    }

    [Fact]
    public void Eliminar_DosHijosTrasRotacionDI_ConservaValores()
    {
        ArbolAvl<int, string> arbol = CrearCon(10, 5, 20, 15, 30, 12); // la insercion de 12 provoca DI en la raiz

        Assert.True(arbol.Eliminar(10)); // 10 tiene dos hijos (5 y 12); sucesor 12

        Assert.Equal(new[] { 5, 12, 15, 20, 30 }, arbol.RecorridoInorden());
        Assert.Equal("v12", arbol[12]);
        arbol.ValidarInvariantes();
    }

    [Fact]
    public void Eliminar_ProvocaDesbalanceDD_RotaALaIzquierda()
    {
        ArbolAvl<int, string> arbol = CrearCon(2, 1, 3, 4);

        arbol.Eliminar(1); // el nodo 2 queda con balance -2 y su hijo derecho con -1

        Assert.Equal(new[] { 3, 2, 4 }, arbol.RecorridoPreorden());
        arbol.ValidarInvariantes();
    }

    [Fact]
    public void Eliminar_ProvocaDesbalanceID_RotacionDoble()
    {
        ArbolAvl<int, string> arbol = CrearCon(3, 1, 4, 2);

        arbol.Eliminar(4); // el nodo 3 queda con balance +2 y su hijo izquierdo con -1

        Assert.Equal(new[] { 2, 1, 3 }, arbol.RecorridoPreorden());
        arbol.ValidarInvariantes();
    }

    [Fact]
    public void Eliminar_HijoConBalanceCero_UsaRotacionSimple()
    {
        // Tras borrar 5, el nodo 4 queda +2 y su hijo izquierdo 2 tiene balance 0: basta rotacion simple.
        ArbolAvl<int, string> arbol = CrearCon(4, 2, 5, 1, 3);

        arbol.Eliminar(5);

        Assert.Equal(new[] { 2, 1, 4, 3 }, arbol.RecorridoPreorden());
        arbol.ValidarInvariantes();
    }

    [Fact]
    public void Eliminar_UnicoElemento_QuedaVacio()
    {
        ArbolAvl<int, string> arbol = CrearCon(1);

        Assert.True(arbol.Eliminar(1));

        Assert.True(arbol.EstaVacia);
        Assert.Equal(0, arbol.Altura);
    }

    [Fact]
    public void Agregar_Duplicada_NoModificaLaForma()
    {
        ArbolAvl<int, string> arbol = CrearCon(4, 2, 6, 1, 3);
        int[] forma = arbol.RecorridoPreorden();

        Assert.Throws<ClaveDuplicadaException>(() => arbol.Agregar(1, "x"));

        Assert.Equal(forma, arbol.RecorridoPreorden());
        Assert.Equal("v1", arbol[1]);
        arbol.ValidarInvariantes();
    }

    // ---------------- Altura garantizada ----------------

    [Fact]
    public void Altura_VacioYUnNodo_CeroYUno()
    {
        Assert.Equal(0, new ArbolAvl<int, int>().Altura);
        Assert.Equal(1, CrearCon(7).Altura);
    }

    [Fact]
    public void Agregar_ClavesConsecutivas_AlturaDentroDeLaCotaEnCadaPaso()
    {
        var arbol = new ArbolAvl<int, int>();
        for (int i = 1; i <= 5_000; i++)
        {
            arbol.Agregar(i, i);
            AssertAlturaAvl(arbol.Altura, i);
        }

        arbol.ValidarInvariantes();
    }

    [Fact]
    public void Agregar_100000ClavesConsecutivas_AlturaLogaritmica()
    {
        var arbol = new ArbolAvl<int, int>();
        for (int i = 1; i <= 100_000; i++)
        {
            arbol.Agregar(i, i);
        }

        AssertAlturaAvl(arbol.Altura, 100_000);
        Assert.True(arbol.Altura <= 18); // un ABB simple tendria altura 100,000
        Assert.Equal(1, arbol.Minimo());
        Assert.Equal(100_000, arbol.Maximo());
        arbol.ValidarInvariantes();
    }

    [Fact]
    public void Agregar_ClavesDescendentes_AlturaLogaritmica()
    {
        var arbol = new ArbolAvl<int, int>();
        for (int i = 10_000; i >= 1; i--)
        {
            arbol.Agregar(i, i);
        }

        AssertAlturaAvl(arbol.Altura, 10_000);
        arbol.ValidarInvariantes();
    }

    [Fact]
    public void Propiedad_InsercionesYEliminacionesAleatorias_InvariantesSiempreValidas()
    {
        var arbol = new ArbolAvl<int, int>();
        var oraculo = new SortedSet<int>(); // nativo, solo como referencia
        var azar = new Random(SemillaFija);
        for (int paso = 0; paso < 5_000; paso++)
        {
            int clave = azar.Next(500);
            if (azar.Next(2) == 0)
            {
                arbol[clave] = paso;
                oraculo.Add(clave);
            }
            else
            {
                Assert.Equal(oraculo.Remove(clave), arbol.Eliminar(clave));
            }

            arbol.ValidarInvariantes(); // en CADA paso: orden, alturas y balance
            AssertAlturaAvl(arbol.Altura, arbol.Contar);
        }

        Assert.Equal(oraculo.ToArray(), arbol.RecorridoInorden());
    }

    // ---------------- Minimo / Maximo ----------------

    [Fact]
    public void MinimoYMaximo_ArbolVacio_LanzanEstructuraVacia()
    {
        var arbol = new ArbolAvl<int, int>();

        Assert.Throws<EstructuraVaciaException>(() => arbol.Minimo());
        Assert.Throws<EstructuraVaciaException>(() => arbol.Maximo());
    }

    [Fact]
    public void MinimoYMaximo_ConElementos_DevuelvenExtremos()
    {
        ArbolAvl<int, string> arbol = CrearCon(50, 20, 80, 10, 90, 60);

        Assert.Equal(10, arbol.Minimo());
        Assert.Equal(90, arbol.Maximo());
    }

    [Fact]
    public void MinimoYMaximo_UnElemento_SonElMismo()
    {
        ArbolAvl<int, string> arbol = CrearCon(5);

        Assert.Equal(5, arbol.Minimo());
        Assert.Equal(5, arbol.Maximo());
    }

    // ---------------- Recorridos ----------------

    [Fact]
    public void Recorridos_ArbolCompletoDeSiete_OrdenesEsperados()
    {
        ArbolAvl<int, string> arbol = CrearCon(4, 2, 6, 1, 3, 5, 7);

        Assert.Equal(new[] { 1, 2, 3, 4, 5, 6, 7 }, arbol.RecorridoInorden());
        Assert.Equal(new[] { 4, 2, 1, 3, 6, 5, 7 }, arbol.RecorridoPreorden());
        Assert.Equal(new[] { 1, 3, 2, 5, 7, 6, 4 }, arbol.RecorridoPostorden());
    }

    [Fact]
    public void Recorridos_ArbolVacio_ArreglosVacios()
    {
        var arbol = new ArbolAvl<int, int>();

        Assert.Empty(arbol.RecorridoInorden());
        Assert.Empty(arbol.RecorridoPreorden());
        Assert.Empty(arbol.RecorridoPostorden());
    }

    [Fact]
    public void Valores_SalenEnOrdenDeClave()
    {
        ArbolAvl<int, string> arbol = CrearCon(3, 1, 2);

        Assert.Equal(new[] { "v1", "v2", "v3" }, arbol.Valores());
    }

    [Fact]
    public void ComparadorInvertido_ClavesEnOrdenDescendente()
    {
        var arbol = new ArbolAvl<int, int>(Comparer<int>.Create((a, b) => b.CompareTo(a)));
        foreach (int c in new[] { 3, 1, 4, 5, 2 })
        {
            arbol.Agregar(c, c);
        }

        Assert.Equal(new[] { 5, 4, 3, 2, 1 }, arbol.Claves());
        Assert.Equal(5, arbol.Minimo()); // "minimo" segun el comparador
        arbol.ValidarInvariantes();
    }

    [Fact]
    public void ClavesString_PorDefectoOrdenOrdinal()
    {
        var arbol = new ArbolAvl<string, int>();
        arbol.Agregar("b", 1);
        arbol.Agregar("B", 2);
        arbol.Agregar("a", 3);

        Assert.Equal(new[] { "B", "a", "b" }, arbol.Claves()); // 'B' (66) < 'a' (97) < 'b' (98)
    }

    // ---------------- BuscarRango ----------------

    [Fact]
    public void BuscarRango_LimitesPresentes_IncluyeAmbos()
    {
        ArbolAvl<int, string> arbol = CrearCon(10, 20, 30, 40, 50);

        Assert.Equal(new[] { 20, 30, 40 }, arbol.BuscarRango(20, 40));
    }

    [Fact]
    public void BuscarRango_LimitesAusentes_DevuelveLasDeEnMedio()
    {
        ArbolAvl<int, string> arbol = CrearCon(10, 20, 30, 40, 50);

        Assert.Equal(new[] { 20, 30 }, arbol.BuscarRango(15, 35));
    }

    [Fact]
    public void BuscarRango_SinCoincidencias_ArregloVacio()
    {
        ArbolAvl<int, string> arbol = CrearCon(10, 20, 30);

        Assert.Empty(arbol.BuscarRango(21, 29));
        Assert.Empty(arbol.BuscarRango(31, 100));
        Assert.Empty(new ArbolAvl<int, int>().BuscarRango(0, 10));
    }

    [Fact]
    public void BuscarRango_DesdeIgualAHasta_DevuelveEsaClave()
    {
        Assert.Equal(new[] { 20 }, CrearCon(10, 20, 30).BuscarRango(20, 20));
    }

    [Fact]
    public void BuscarRango_RangoQueLoCubreTodo_DevuelveTodas()
    {
        ArbolAvl<int, string> arbol = CrearCon(5, 3, 8, 1);

        Assert.Equal(arbol.RecorridoInorden(), arbol.BuscarRango(int.MinValue, int.MaxValue));
    }

    [Fact]
    public void BuscarRango_DesdeMayorQueHasta_LanzaArgumentOutOfRange()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CrearCon(1).BuscarRango(5, 1));
    }

    [Fact]
    public void BuscarRango_LimiteNulo_LanzaArgumentNull()
    {
        var arbol = new ArbolAvl<string, int>();

        Assert.Throws<ArgumentNullException>(() => arbol.BuscarRango(null!, "z"));
        Assert.Throws<ArgumentNullException>(() => arbol.BuscarRango("a", null!));
    }

    [Fact]
    public void BuscarRango_GuiasConsecutivas_RangoDeGuias()
    {
        var arbol = new ArbolAvl<string, int>();
        for (int i = 1; i <= 1_000; i++)
        {
            arbol.Agregar($"GUIA-{i:D6}", i);
        }

        string[] rango = arbol.BuscarRango("GUIA-000100", "GUIA-000104");

        Assert.Equal(new[] { "GUIA-000100", "GUIA-000101", "GUIA-000102", "GUIA-000103", "GUIA-000104" }, rango);
    }

    [Fact]
    public void BuscarRango_Aleatorio_IgualQueFiltrarConLinq()
    {
        var azar = new Random(SemillaFija);
        var arbol = new ArbolAvl<int, int>();
        var todas = new HashSet<int>();
        while (todas.Count < 5_000)
        {
            int c = azar.Next(100_000);
            if (todas.Add(c))
            {
                arbol.Agregar(c, c);
            }
        }

        for (int i = 0; i < 200; i++)
        {
            int a = azar.Next(100_000);
            int b = azar.Next(100_000);
            int desde = Math.Min(a, b);
            int hasta = Math.Max(a, b);

            int[] esperado = todas.Where(c => c >= desde && c <= hasta).Order().ToArray();
            Assert.Equal(esperado, arbol.BuscarRango(desde, hasta));
        }
    }

    [Fact]
    public void BuscarRango_RangoPequenoEnArbolGrande_ComparacionesOLogNMasK()
    {
        var contador = new ComparadorContador();
        var arbol = new ArbolAvl<int, int>(contador);
        const int n = 65_536;
        for (int i = 0; i < n; i++)
        {
            arbol.Agregar(i, i);
        }

        contador.Comparaciones = 0;
        int[] rango = arbol.BuscarRango(30_000, 30_009); // k = 10

        Assert.Equal(10, rango.Length);
        // Cada nodo visitado cuesta 2 comparaciones; se visitan O(log n + k) nodos.
        // Con log2(65536) = 16 y k = 10, recorrer todo el arbol costaria 131,072 comparaciones.
        Assert.True(contador.Comparaciones <= 4 * (16 + 10), $"Comparaciones: {contador.Comparaciones}");
    }

    // ---------------- ValidarInvariantes detecta corrupcion ----------------

    [Fact]
    public void ValidarInvariantes_OrdenCorrompido_LanzaInvarianteViolada()
    {
        var comparador = new ComparadorConmutable();
        var arbol = new ArbolAvl<int, int>(comparador);
        for (int i = 0; i < 10; i++)
        {
            arbol.Agregar(i, i);
        }

        arbol.ValidarInvariantes(); // correcto con el orden original
        comparador.Invertido = true; // el mismo arbol, visto con el orden contrario, ya no es ABB

        Assert.Throws<InvarianteVioladaException>(() => arbol.ValidarInvariantes());
    }

    [Fact]
    public void ValidarInvariantes_ArbolVacio_NoLanza()
    {
        new ArbolAvl<int, int>().ValidarInvariantes();
    }
}
