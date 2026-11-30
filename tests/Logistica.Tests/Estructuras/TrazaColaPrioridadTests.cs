using Logistica.Estructuras.NoLineales;

namespace Logistica.Tests.Estructuras;

public class TrazaColaPrioridadTests
{
    private static ColaPrioridad<string, int> ColaCon(params int[] prioridades)
    {
        var cola = new ColaPrioridad<string, int>();
        foreach (int p in prioridades)
        {
            cola.Encolar($"e{p}", p);
        }

        return cola;
    }

    private static int[] Prioridades(EntradaMonticulo<string, int>[] entradas) => Array.ConvertAll(entradas, e => e.Prioridad);

    [Fact]
    public void Encolar_UnElemento_SinPasosYElNuevoQuedaEnLaRaiz()
    {
        var cola = new ColaPrioridad<string, int>();

        TrazaOperacionMonticulo<string, int> traza = TrazaColaPrioridad.Encolar(cola, "a", 5);

        Assert.Equal(OperacionMonticulo.Encolar, traza.Operacion);
        Assert.Empty(traza.Pasos);
        Assert.Equal(new[] { 5 }, Prioridades(traza.Antes)); // el nuevo ya esta al final
        Assert.Equal(new[] { 5 }, Prioridades(traza.Despues));
    }

    [Fact]
    public void Encolar_SegundoMasUrgente_ComparaConElPadreEIntercambia()
    {
        ColaPrioridad<string, int> cola = ColaCon(5);

        TrazaOperacionMonticulo<string, int> traza = TrazaColaPrioridad.Encolar(cola, "b", 1);

        Assert.Equal(
            new[]
            {
                new PasoMonticulo(OperacionMonticulo.Encolar, 1, 0, TipoPasoMonticulo.Comparar),
                new PasoMonticulo(OperacionMonticulo.Encolar, 1, 0, TipoPasoMonticulo.Intercambiar),
            },
            traza.Pasos);
        Assert.Equal(new[] { 5, 1 }, Prioridades(traza.Antes));
        Assert.Equal(new[] { 1, 5 }, Prioridades(traza.Despues));
    }

    [Fact]
    public void Desencolar_DosElementos_MueveElUltimoALaRaizYLoRetira()
    {
        ColaPrioridad<string, int> cola = ColaCon(1, 5);

        TrazaOperacionMonticulo<string, int> traza = TrazaColaPrioridad.Desencolar(cola, out string extraido);

        Assert.Equal("e1", extraido);
        Assert.Equal(new PasoMonticulo(OperacionMonticulo.Desencolar, 0, 1, TipoPasoMonticulo.Intercambiar), traza.Pasos[0]);
        Assert.Equal(new[] { 5 }, Prioridades(traza.Despues));
        Assert.Equal(new[] { 5 }, Prioridades(traza.Reproducir()[^1]));
    }

    [Fact]
    public void Desencolar_UnElemento_QuedaVacia()
    {
        ColaPrioridad<string, int> cola = ColaCon(3);

        TrazaOperacionMonticulo<string, int> traza = TrazaColaPrioridad.Desencolar(cola, out _);

        Assert.Equal(new PasoMonticulo(OperacionMonticulo.Desencolar, 0, 0, TipoPasoMonticulo.Intercambiar), Assert.Single(traza.Pasos));
        Assert.Empty(traza.Despues);
        Assert.Empty(traza.Reproducir()[^1]);
    }

    [Fact]
    public void QuinceElementos_CadaOperacionReproduceElMonticuloFinal()
    {
        var cola = new ColaPrioridad<string, int>();
        int[] prioridades = { 50, 20, 70, 10, 90, 30, 60, 5, 80, 40, 15, 65, 25, 85, 1 };
        using GrabacionMonticulo<string, int> grabacion = TrazaColaPrioridad.Grabar(cola);
        foreach (int p in prioridades)
        {
            cola.Encolar($"e{p}", p);
        }

        for (int i = 0; i < 7; i++)
        {
            cola.Desencolar();
        }

        TrazaOperacionMonticulo<string, int>[] operaciones = grabacion.Operaciones();

        Assert.Equal(22, operaciones.Length);
        foreach (TrazaOperacionMonticulo<string, int> op in operaciones)
        {
            EntradaMonticulo<string, int>[][] estados = op.Reproducir();
            Assert.Equal(op.Pasos.Length + 1, estados.Length); // estado inicial + uno por paso
            Assert.Equal(Prioridades(op.Despues), Prioridades(estados[^1]));
            AssertEsMonticulo(op.Despues);
        }

        Assert.Equal(TrazaColaPrioridad.Instantanea(cola), operaciones[^1].Despues);
        Assert.Contains(operaciones[14].Pasos, p => p.Tipo == TipoPasoMonticulo.Intercambiar); // el 1 sube hasta la raiz
    }

    [Fact]
    public void Grabar_AlTerminar_QuitaElRegistroYLaColaSigueFuncionando()
    {
        ColaPrioridad<string, int> cola = ColaCon(3, 1);
        using (TrazaColaPrioridad.Grabar(cola))
        {
            cola.Encolar("x", 2);
        }

        Assert.Null(cola.RegistroMonticulo);
        Assert.Equal("e1", cola.Desencolar());
        Assert.Throws<ArgumentException>(() =>
        {
            using GrabacionMonticulo<string, int> a = TrazaColaPrioridad.Grabar(cola);
            using GrabacionMonticulo<string, int> b = TrazaColaPrioridad.Grabar(cola); // ya hay una activa
        });
        Assert.Null(cola.RegistroMonticulo);
    }

    [Fact]
    public void Argumentos_Nulos_Lanzan()
    {
        Assert.Throws<ArgumentNullException>(() => TrazaColaPrioridad.Grabar<string, int>(null!));
        Assert.Throws<ArgumentNullException>(() => TrazaColaPrioridad.Instantanea<string, int>(null!));
    }

    /// <summary>
    /// Costo cero sin grabacion: encolar en orden inverso (cada elemento sube hasta la raiz) asigna lo mismo que en orden
    /// creciente (nadie sube), y desencolar todo no asigna nada en ensamblados optimizados.
    /// </summary>
    [Fact]
    public void SinGrabacion_LosIntercambiosNoAsignanMemoria()
    {
        const int N = 4096;
        Medir(Ascendentes(N), out _); // calentamiento (JIT)
        Medir(Descendentes(N), out _);

        long subiendo = Medir(Descendentes(N), out long desencolarSubiendo);
        long sinSubir = Medir(Ascendentes(N), out long desencolarSinSubir);

        Assert.Equal(sinSubir, subiendo);
        Assert.Equal(desencolarSinSubir, desencolarSubiendo);
        bool optimizado = System.Reflection.CustomAttributeExtensions
            .GetCustomAttribute<System.Diagnostics.DebuggableAttribute>(typeof(ColaPrioridad<,>).Assembly)?.IsJITOptimizerDisabled != true;
        if (optimizado)
        {
            Assert.Equal(0, desencolarSubiendo);
        }
    }

    private static long Medir(int[] prioridades, out long desencolar)
    {
        var cola = new ColaPrioridad<int, int>();
        long antes = GC.GetAllocatedBytesForCurrentThread();
        foreach (int p in prioridades)
        {
            cola.Encolar(p, p);
        }

        long encolar = GC.GetAllocatedBytesForCurrentThread() - antes;
        antes = GC.GetAllocatedBytesForCurrentThread();
        while (cola.IntentarDesencolar(out _, out _))
        {
        }

        desencolar = GC.GetAllocatedBytesForCurrentThread() - antes;
        return encolar;
    }

    private static int[] Ascendentes(int n)
    {
        var datos = new int[n];
        for (int i = 0; i < n; i++)
        {
            datos[i] = i;
        }

        return datos;
    }

    private static int[] Descendentes(int n)
    {
        var datos = new int[n];
        for (int i = 0; i < n; i++)
        {
            datos[i] = n - i;
        }

        return datos;
    }

    private static void AssertEsMonticulo(EntradaMonticulo<string, int>[] arreglo)
    {
        for (int i = 1; i < arreglo.Length; i++)
        {
            Assert.True(arreglo[(i - 1) / 2].Prioridad <= arreglo[i].Prioridad, $"Padre mayor que el hijo en {i}");
        }
    }
}
