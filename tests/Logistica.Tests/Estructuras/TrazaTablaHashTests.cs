using Logistica.Estructuras.NoLineales.Hash;

namespace Logistica.Tests.Estructuras;

public class TrazaTablaHashTests
{
    private static string[] Guias(int n)
    {
        var guias = new string[n];
        for (int i = 0; i < n; i++)
        {
            guias[i] = $"GUIA-{i + 1:D6}";
        }

        return guias;
    }

    [Fact]
    public void Insertar_DoceGuiasEnOchoCubetas_IndiceEsDispersionYMascaraEnCadaPaso()
    {
        PasoTrazaHash[] pasos = TrazaTablaHash.Insertar(Guias(12), cubetasIniciales: 8);

        var fnv = new DispersionFnv1a();
        Assert.Equal(12, pasos.Length);
        foreach (PasoTrazaHash paso in pasos)
        {
            Assert.Equal(fnv.Dispersar(paso.Clave), paso.Dispersion);
            Assert.Equal((int)(paso.Dispersion & (uint)(paso.Cubetas - 1)), paso.Indice);
            Assert.Equal(paso.LongitudCadena > 1, paso.Colision);
        }
    }

    /// <summary>Con m = 8 el umbral es 6: el 7o (7/8 = 0.875 &gt; 0.75) dispara 8 -&gt; 16; con 16 el umbral es 12.</summary>
    [Fact]
    public void Insertar_RehashExactamenteAlSuperarElFactorDeCargaMaximo()
    {
        PasoTrazaHash[] pasos = TrazaTablaHash.Insertar(Guias(30), cubetasIniciales: 8);

        for (int i = 0; i < pasos.Length; i++)
        {
            int n = i + 1;
            bool supera = (double)n / pasos[i].CubetasAntes > TablaHash<string, string>.FactorCargaMaximo;
            Assert.Equal(supera, pasos[i].Rehash);
            Assert.Equal(supera ? pasos[i].CubetasAntes * 2 : pasos[i].CubetasAntes, pasos[i].Cubetas);
            Assert.Equal((double)n / pasos[i].CubetasAntes, pasos[i].FactorCargaAntes, 12);
        }

        Assert.Equal(new[] { 7, 13, 25 }, Array.ConvertAll(Array.FindAll(pasos, p => p.Rehash), p => p.NumeroPaso));
    }

    [Fact]
    public void Insertar_GuiasPorDefecto_TienenColisionYRehash()
    {
        PasoTrazaHash[] pasos = TrazaTablaHash.Insertar(Guias(12), cubetasIniciales: 8);

        PasoTrazaHash rehash = Assert.Single(pasos, p => p.Rehash);
        Assert.Equal("GUIA-000007", rehash.Clave);
        Assert.Equal(new[] { "GUIA-000010", "GUIA-000011" }, Array.ConvertAll(Array.FindAll(pasos, p => p.Colision), p => p.Clave));
    }

    [Fact]
    public void Colisiones_CoincidenConVisualizarCubetas()
    {
        var tabla = new TablaHash<string, string>(cubetasIniciales: 16);
        PasoTrazaHash[] pasos = TrazaTablaHash.Insertar(tabla, Guias(12)); // 12 en 16: sin rehash

        string vista = tabla.VisualizarCubetas();

        Assert.DoesNotContain(pasos, p => p.Rehash);
        foreach (PasoTrazaHash paso in pasos)
        {
            string linea = Array.Find(vista.Split(Environment.NewLine), l => l.StartsWith($"[{paso.Indice,2}]", StringComparison.Ordinal))!;
            Assert.Contains(paso.Clave, linea);
        }

        int conColision = Array.FindAll(pasos, p => p.Colision).Length;
        Assert.Equal(12 - tabla.CubetasOcupadas, conColision); // cada colision es un nodo de mas en una cubeta ocupada
    }

    [Fact]
    public void VisualizarCubetas_CadenasEnOrdenDeLaCubetaYResumen()
    {
        var tabla = new TablaHash<string, string>(cubetasIniciales: 16);
        TrazaTablaHash.Insertar(tabla, Guias(12));

        string[] lineas = tabla.VisualizarCubetas().Split(Environment.NewLine);

        Assert.Equal("Tabla hash: n = 12, m = 16, factor de carga = 0.75, cadena maxima = 2, rehashes = 0", lineas[0]);
        Assert.Equal(17, lineas.Length);
        Assert.Equal("[ 3] GUIA-000010 -> GUIA-000009 -> ∅", lineas[4]); // las nuevas entran al inicio
        Assert.Contains(lineas, l => l.EndsWith("] ∅", StringComparison.Ordinal)); // cubeta vacia
    }

    [Fact]
    public void VisualizarCubetas_MasCubetasQueElMaximo_LasResume()
    {
        var tabla = new TablaHash<string, string>(cubetasIniciales: 64);

        string[] lineas = tabla.VisualizarCubetas(maxCubetas: 4).Split(Environment.NewLine);

        Assert.Equal(6, lineas.Length);
        Assert.Equal("... (60 cubetas mas sin mostrar)", lineas[^1]);
        Assert.Throws<ArgumentOutOfRangeException>(() => tabla.VisualizarCubetas(0));
    }

    [Fact]
    public void FormatearTrazaHash_TablaConDispersionHexadecimalColisionYRehash()
    {
        string[] lineas = TrazaTablaHash.FormatearTrazaHash(TrazaTablaHash.Insertar(Guias(12), 8)).Split(Environment.NewLine);

        Assert.StartsWith("Paso | Clave", lineas[0]);
        Assert.Equal(14, lineas.Length);
        Assert.Contains("0xB9FA946B", lineas[2]); // FNV-1a de GUIA-000001
        Assert.Contains("8 -> 16 (n/m = 0.875)", lineas[8]);
        Assert.Contains("si", lineas[11]); // GUIA-000010 colisiona
    }

    [Fact]
    public void Insertar_ArgumentosInvalidos_Lanzan()
    {
        Assert.Throws<ArgumentNullException>(() => TrazaTablaHash.Insertar(null!));
        Assert.Throws<ArgumentNullException>(() => TrazaTablaHash.Insertar(null!, Guias(1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => TrazaTablaHash.Insertar(Guias(1), cubetasIniciales: 0));
        Assert.Throws<ArgumentException>(() => TrazaTablaHash.Insertar(Guias(1), cubetasIniciales: 12)); // no es potencia de 2
        Assert.Throws<ArgumentNullException>(() => TrazaTablaHash.FormatearTrazaHash(null!));
    }
}
