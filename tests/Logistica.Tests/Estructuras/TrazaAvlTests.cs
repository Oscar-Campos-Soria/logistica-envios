using Logistica.Estructuras.Excepciones;
using Logistica.Estructuras.NoLineales.Arboles;

namespace Logistica.Tests.Estructuras;

public class TrazaAvlTests
{
    [Theory]
    // Casos minimos de 3 nodos: el tercero desbalancea la raiz (factor = altura izq - altura der).
    [InlineData(new[] { 30, 20, 10 }, TipoRotacion.II, 30, 2, 20)] // izquierda-izquierda: simple a la derecha
    [InlineData(new[] { 10, 20, 30 }, TipoRotacion.DD, 10, -2, 20)] // derecha-derecha: simple a la izquierda
    [InlineData(new[] { 30, 10, 20 }, TipoRotacion.ID, 30, 2, 20)] // izquierda-derecha: doble
    [InlineData(new[] { 10, 30, 20 }, TipoRotacion.DI, 10, -2, 20)] // derecha-izquierda: doble
    public void Insertar_CasoMinimoDeTresNodos_RegistraLaRotacionConSuPivote(
        int[] claves, TipoRotacion tipo, int desbalanceado, int factor, int pivote)
    {
        PasoTrazaAvl<int>[] pasos = TrazaAvl.Insertar(claves);

        Assert.Empty(pasos[0].Rotaciones);
        Assert.Empty(pasos[1].Rotaciones);
        RotacionAvl<int> rotacion = Assert.Single(pasos[2].Rotaciones);
        Assert.Equal(tipo, rotacion.Tipo);
        Assert.Equal(desbalanceado, rotacion.NodoDesbalanceado);
        Assert.Equal(factor, rotacion.FactorBalance);
        Assert.Equal(pivote, rotacion.Pivote);
        Assert.Equal(2, pasos[2].AlturaDespues);
    }

    /// <summary>
    /// Calculo a mano (factor = altura izquierda - altura derecha):
    /// <code>
    /// 10: raiz.                                   altura 1
    /// 20: 10 -&gt; d 20.                          altura 2
    /// 30: 10(-2) con hijo derecho 20(-1): DD en 10, pivote 20 -&gt; 20(10, 30).   altura 2
    /// 40: 20 -&gt; 30 -&gt; d 40.                  altura 3
    /// 50: 30(-2) con hijo 40(-1): DD en 30, pivote 40 -&gt; 20(10, 40(30, 50)).  altura 3
    /// 25: camino 20 -&gt; 40 -&gt; 30; 20(-2) con hijo derecho 40(+1): DI en 20 (derecha en 40, izquierda en 20),
    ///     pivote 30 -&gt; 30(20(10, 25), 40(-, 50)).                                altura 3
    /// </code>
    /// </summary>
    [Fact]
    public void Insertar_10_20_30_40_50_25_RotacionesYDibujoEsperados()
    {
        var arbol = new ArbolAvl<int, int>();

        PasoTrazaAvl<int>[] pasos = TrazaAvl.Insertar(arbol, new[] { 10, 20, 30, 40, 50, 25 });

        Assert.Equal(new[] { 1, 2, 2, 3, 3, 3 }, Array.ConvertAll(pasos, p => p.AlturaDespues));
        Assert.Equal(new[] { 0, 0, 1, 0, 1, 1 }, Array.ConvertAll(pasos, p => p.Rotaciones.Length));
        Assert.Equal(new RotacionAvl<int>(TipoRotacion.DD, 10, -2, 20), pasos[2].Rotaciones[0]);
        Assert.Equal(new RotacionAvl<int>(TipoRotacion.DD, 30, -2, 40), pasos[4].Rotaciones[0]);
        Assert.Equal(new RotacionAvl<int>(TipoRotacion.DI, 20, -2, 30), pasos[5].Rotaciones[0]);
        Assert.Empty(pasos[0].Camino);
        Assert.Equal(new[] { 20, 40, 30 }, pasos[5].Camino);
        Assert.Equal(new[] { 30, 20, 10, 25, 40, 50 }, arbol.RecorridoPreorden());
        arbol.ValidarInvariantes();

        string esperado = string.Join(
            Environment.NewLine,
            "                      30(0)",
            "                 /         \\",
            "        20(0)               40(-1)",
            "      /      \\                    \\",
            " 10(0)         25(0)                50(0)");
        Assert.Equal(esperado, DibujoArbol.Dibujar(arbol));
    }

    [Fact]
    public void FormatearTrazaAvl_Secuencia_TablaConRotacionPivoteYAltura()
    {
        string tabla = TrazaAvl.FormatearTrazaAvl(TrazaAvl.Insertar(new[] { 10, 20, 30, 40, 50, 25 }));
        string[] lineas = tabla.Split(Environment.NewLine);

        Assert.StartsWith("Paso | Clave | Camino", lineas[0]);
        Assert.Equal(8, lineas.Length); // encabezado, separador y 6 pasos
        Assert.Contains("DD en 10 (fb -2)", lineas[4]);
        Assert.Contains("DI en 20 (fb -2)", lineas[7]);
        Assert.Contains("20 -> 40 -> 30", lineas[7]);
        Assert.EndsWith("3", lineas[7].TrimEnd());
    }

    [Fact]
    public void Insertar_ClaveDuplicada_LanzaYLaTrazaNoDejaRegistroActivo()
    {
        var arbol = new ArbolAvl<int, int>();

        Assert.Throws<ClaveDuplicadaException>(() => TrazaAvl.Insertar(arbol, new[] { 10, 20, 10 }));

        Assert.Null(arbol.RegistroRotaciones); // se quita aunque falle
        Assert.Equal(2, arbol.Contar);
    }

    [Fact]
    public void Insertar_ArgumentosNulos_LanzanArgumentNull()
    {
        Assert.Throws<ArgumentNullException>(() => TrazaAvl.Insertar<int>(null!));
        Assert.Throws<ArgumentNullException>(() => TrazaAvl.Insertar(null!, new[] { 1 }));
        Assert.Throws<ArgumentNullException>(() => TrazaAvl.FormatearTrazaAvl<int>(null!));
        Assert.Throws<ArgumentNullException>(() => DibujoArbol.Dibujar<int, int>(null!));
    }

    [Fact]
    public void Insertar_ConYSinTraza_ProducenElMismoArbol()
    {
        int[] claves = new int[500];
        for (int i = 0; i < claves.Length; i++)
        {
            claves[i] = (i * 7919) % 100_003; // distintas
        }

        var sinTraza = new ArbolAvl<int, int>();
        foreach (int clave in claves)
        {
            sinTraza.Agregar(clave, clave);
        }

        var conTraza = new ArbolAvl<int, int>();
        PasoTrazaAvl<int>[] pasos = TrazaAvl.Insertar(conTraza, claves);

        Assert.Equal(sinTraza.RecorridoPreorden(), conTraza.RecorridoPreorden());
        Assert.Equal(sinTraza.Altura, pasos[^1].AlturaDespues);
    }

    /// <summary>
    /// Costo cero sin traza. Las claves consecutivas provocan cientos de rotaciones y las de un recorrido por niveles del
    /// arbol perfecto ninguna; si el registro opcional costara algo por rotacion, las consecutivas asignarian mas.
    /// La llamada es <c>registro?.Registrar(...)</c>: con <c>null</c> ni siquiera se evaluan los argumentos.
    /// En ensamblados optimizados (Release) se exige ademas que cada insercion asigne EXACTAMENTE un nodo; en Debug el
    /// JIT sin optimizar agrega 24 B por insercion (una caja en la validacion generica de la clave, tambien antes de la traza).
    /// </summary>
    [Fact]
    public void Agregar_SinTraza_LasRotacionesNoAsignanMemoria()
    {
        const int N = 1023; // arbol perfecto de 10 niveles
        int[] consecutivas = new int[N];
        for (int i = 0; i < N; i++)
        {
            consecutivas[i] = i + 1;
        }

        int[] porNiveles = PorNiveles(1, N);
        Assert.True(Array.FindAll(TrazaAvl.Insertar(consecutivas), p => p.Rotaciones.Length > 0).Length > 500);
        Assert.DoesNotContain(TrazaAvl.Insertar(porNiveles), p => p.Rotaciones.Length > 0);

        long conRotaciones = BytesAlInsertar(consecutivas);
        long sinRotaciones = BytesAlInsertar(porNiveles);

        Assert.Equal(sinRotaciones, conRotaciones);
        bool optimizado = System.Reflection.CustomAttributeExtensions
            .GetCustomAttribute<System.Diagnostics.DebuggableAttribute>(typeof(ArbolAvl<,>).Assembly)?.IsJITOptimizerDisabled != true;
        if (optimizado)
        {
            Assert.Equal(N * (BytesDeNodos(N) / N), conRotaciones);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(7)]
    [InlineData(15)]
    [InlineData(31)]
    public void Dibujar_HastaTreintaYUnNodos_MuestraCadaClaveUnaVez(int nodos)
    {
        var arbol = new ArbolAvl<int, int>();
        InsertarConsecutivas(arbol, nodos);

        string dibujo = DibujoArbol.Dibujar(arbol);

        if (nodos == 0)
        {
            Assert.Equal("(arbol vacio)", dibujo);
            return;
        }

        string[] lineas = dibujo.Split(Environment.NewLine);
        for (int clave = 1; clave <= nodos; clave++)
        {
            Assert.Single(System.Text.RegularExpressions.Regex.Matches(dibujo, $@"(?<!\d){clave}\(0\)"));
        }

        if (nodos <= 15)
        {
            // de arriba hacia abajo: niveles de claves intercalados con lineas de ramas
            Assert.Equal((2 * arbol.Altura) - 1, lineas.Length);
            Assert.Equal($"{(nodos + 1) / 2}(0)", lineas[0].Trim());
        }
        else
        {
            // de lado: una linea por nodo, sangria de 4 espacios por nivel, la raiz sin sangria
            Assert.Equal(nodos, lineas.Length);
            Assert.Contains("16(0)", Array.Find(lineas, l => !l.StartsWith(' ')));
        }
    }

    [Fact]
    public void Dibujar_TreintaYDosNodos_LanzaArgumentOutOfRange()
    {
        var arbol = new ArbolAvl<int, int>();
        InsertarConsecutivas(arbol, 32);

        Assert.Throws<ArgumentOutOfRangeException>(() => DibujoArbol.Dibujar(arbol));
    }

    private static void InsertarConsecutivas(ArbolAvl<int, int> arbol, int n)
    {
        for (int i = 1; i <= n; i++)
        {
            arbol.Agregar(i, i);
        }
    }

    private static long BytesAlInsertar(int[] claves)
    {
        var calentamiento = new ArbolAvl<int, int>();
        foreach (int clave in claves)
        {
            calentamiento.Agregar(clave, clave); // JIT de todos los caminos antes de medir
        }

        var arbol = new ArbolAvl<int, int>();
        long antes = GC.GetAllocatedBytesForCurrentThread();
        foreach (int clave in claves)
        {
            arbol.Agregar(clave, clave);
        }

        return GC.GetAllocatedBytesForCurrentThread() - antes;
    }

    /// <summary>Claves de [desde, hasta] en el orden por niveles del ABB perfecto (cola de rangos con un arreglo).</summary>
    private static int[] PorNiveles(int desde, int hasta)
    {
        var resultado = new int[hasta - desde + 1];
        var rangos = new (int Desde, int Hasta)[resultado.Length];
        int frente = 0;
        int fin = 0;
        int k = 0;
        rangos[fin++] = (desde, hasta);
        while (frente < fin)
        {
            (int d, int h) = rangos[frente++];
            if (d > h)
            {
                continue;
            }

            int medio = (d + h) / 2;
            resultado[k++] = medio;
            if (d <= medio - 1)
            {
                rangos[fin++] = (d, medio - 1);
            }

            if (medio + 1 <= h)
            {
                rangos[fin++] = (medio + 1, h);
            }
        }

        return resultado;
    }

    private static long BytesDeNodos(int n)
    {
        var nodos = new NodoAvl<int, int>[n]; // el arreglo se reserva antes de medir
        long antes = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < n; i++)
        {
            nodos[i] = new NodoAvl<int, int>(i, i);
        }

        long bytes = GC.GetAllocatedBytesForCurrentThread() - antes;
        GC.KeepAlive(nodos);
        return bytes;
    }
}
