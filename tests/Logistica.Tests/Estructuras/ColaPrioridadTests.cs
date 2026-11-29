using Logistica.Estructuras.Excepciones;
using Logistica.Estructuras.NoLineales;

namespace Logistica.Tests.Estructuras;

public class ColaPrioridadTests
{
    private const int SemillaFija = 20261129;

    private static int[] DesencolarTodo<TPrioridad>(ColaPrioridad<int, TPrioridad> cola)
    {
        var salida = new int[cola.Contar];
        for (int i = 0; i < salida.Length; i++)
        {
            salida[i] = cola.Desencolar();
        }

        Assert.True(cola.EstaVacia);
        return salida;
    }

    private static int[] Aleatorios(int cantidad, int semilla, int maximo = int.MaxValue)
    {
        var azar = new Random(semilla);
        var valores = new int[cantidad];
        for (int i = 0; i < cantidad; i++)
        {
            valores[i] = azar.Next(maximo);
        }

        return valores;
    }

    [Fact]
    public void Nueva_SinElementos_EstaVacia()
    {
        var cola = new ColaPrioridad<string, int>();

        Assert.True(cola.EstaVacia);
        Assert.Equal(0, cola.Contar);
    }

    [Fact]
    public void Desencolar_ColaVacia_LanzaEstructuraVacia()
    {
        Assert.Throws<EstructuraVaciaException>(() => new ColaPrioridad<string, int>().Desencolar());
    }

    [Fact]
    public void VerFrente_ColaVacia_LanzaEstructuraVacia()
    {
        Assert.Throws<EstructuraVaciaException>(() => new ColaPrioridad<string, int>().VerFrente());
    }

    [Fact]
    public void IntentarDesencolar_ColaVacia_DevuelveFalse()
    {
        var cola = new ColaPrioridad<string, int>();

        Assert.False(cola.IntentarDesencolar(out _, out _));
    }

    [Fact]
    public void IntentarDesencolar_ConElementos_DevuelveElementoYPrioridad()
    {
        var cola = new ColaPrioridad<string, int>();
        cola.Encolar("b", 2);
        cola.Encolar("a", 1);

        Assert.True(cola.IntentarDesencolar(out string? elemento, out int prioridad));
        Assert.Equal("a", elemento);
        Assert.Equal(1, prioridad);
        Assert.Equal(1, cola.Contar);
    }

    [Fact]
    public void Encolar_UnElemento_VerFrenteLoDevuelveSinRetirarlo()
    {
        var cola = new ColaPrioridad<string, int>();
        cola.Encolar("unico", 5);

        Assert.Equal("unico", cola.VerFrente());
        Assert.Equal(1, cola.Contar);
        Assert.Equal("unico", cola.Desencolar());
        Assert.True(cola.EstaVacia);
    }

    [Fact]
    public void Desencolar_PrioridadesDistintas_SaleLaMenorPrimero()
    {
        var cola = new ColaPrioridad<string, int>();
        cola.Encolar("c", 3);
        cola.Encolar("a", 1);
        cola.Encolar("d", 4);
        cola.Encolar("b", 2);

        Assert.Equal("a", cola.Desencolar());
        Assert.Equal("b", cola.Desencolar());
        Assert.Equal("c", cola.Desencolar());
        Assert.Equal("d", cola.Desencolar());
    }

    [Fact]
    public void Desencolar_PrioridadesRepetidas_EsEstableFifo()
    {
        // Simula el despacho: 1 = express, 2 = normal. Los express salen en orden de llegada.
        var cola = new ColaPrioridad<string, int>();
        cola.Encolar("normal-1", 2);
        cola.Encolar("express-1", 1);
        cola.Encolar("normal-2", 2);
        cola.Encolar("express-2", 1);
        cola.Encolar("express-3", 1);
        cola.Encolar("normal-3", 2);

        string[] esperado = { "express-1", "express-2", "express-3", "normal-1", "normal-2", "normal-3" };
        foreach (string e in esperado)
        {
            Assert.Equal(e, cola.Desencolar());
        }
    }

    [Fact]
    public void Desencolar_TodasConLaMismaPrioridad_ComportamientoDeColaFifo()
    {
        var cola = new ColaPrioridad<int, int>();
        for (int i = 0; i < 100; i++)
        {
            cola.Encolar(i, 7);
        }

        Assert.Equal(Enumerable.Range(0, 100).ToArray(), DesencolarTodo(cola));
    }

    [Fact]
    public void Desencolar_PrioridadesAleatoriasRepetidas_IgualAOrdenamientoEstable()
    {
        // 10,000 elementos con solo 10 prioridades distintas -> muchos empates.
        int[] prioridades = Aleatorios(10_000, SemillaFija, maximo: 10);
        var cola = new ColaPrioridad<int, int>();
        for (int i = 0; i < prioridades.Length; i++)
        {
            cola.Encolar(i, prioridades[i]); // el elemento es su orden de llegada
        }

        // OrderBy de LINQ es estable (permitido en pruebas): sirve de oraculo.
        int[] esperado = Enumerable.Range(0, prioridades.Length).OrderBy(i => prioridades[i]).ToArray();
        Assert.Equal(esperado, DesencolarTodo(cola));
    }

    [Fact]
    public void Desencolar_ComparadorInvertido_FuncionaComoMonticuloMaximo()
    {
        var cola = new ColaPrioridad<int, int>(Comparer<int>.Create((a, b) => b.CompareTo(a)));
        foreach (int v in new[] { 5, 1, 9, 3, 7 })
        {
            cola.Encolar(v, v);
        }

        Assert.Equal(new[] { 9, 7, 5, 3, 1 }, DesencolarTodo(cola));
    }

    [Fact]
    public void Desencolar_ComparadorInvertidoConEmpates_SigueSiendoFifo()
    {
        var cola = new ColaPrioridad<string, int>(Comparer<int>.Create((a, b) => b.CompareTo(a)));
        cola.Encolar("bajo", 1);
        cola.Encolar("alto-1", 9);
        cola.Encolar("alto-2", 9);

        Assert.Equal("alto-1", cola.Desencolar());
        Assert.Equal("alto-2", cola.Desencolar());
        Assert.Equal("bajo", cola.Desencolar());
    }

    [Fact]
    public void Propiedad_10000AleatoriosConEncolar_SalenIgualQueArraySort()
    {
        int[] valores = Aleatorios(10_000, SemillaFija);
        var cola = new ColaPrioridad<int, int>();
        foreach (int v in valores)
        {
            cola.Encolar(v, v);
        }

        int[] esperado = (int[])valores.Clone();
        Array.Sort(esperado); // permitido en pruebas: oraculo de referencia

        Assert.Equal(esperado, DesencolarTodo(cola));
    }

    [Fact]
    public void Propiedad_10000AleatoriosConHeapify_SalenIgualQueArraySort()
    {
        int[] valores = Aleatorios(10_000, SemillaFija);
        var pares = new (int Elemento, int Prioridad)[valores.Length];
        for (int i = 0; i < valores.Length; i++)
        {
            pares[i] = (valores[i], valores[i]);
        }

        var cola = new ColaPrioridad<int, int>(pares);
        Assert.Equal(valores.Length, cola.Contar);

        int[] esperado = (int[])valores.Clone();
        Array.Sort(esperado);

        Assert.Equal(esperado, DesencolarTodo(cola));
    }

    [Fact]
    public void Heapify_PrioridadesRepetidas_EsEstableSegunOrdenDelArreglo()
    {
        int[] prioridades = Aleatorios(10_000, SemillaFija + 1, maximo: 5);
        var pares = new (int Elemento, int Prioridad)[prioridades.Length];
        for (int i = 0; i < prioridades.Length; i++)
        {
            pares[i] = (i, prioridades[i]);
        }

        var cola = new ColaPrioridad<int, int>(pares);

        int[] esperado = Enumerable.Range(0, prioridades.Length).OrderBy(i => prioridades[i]).ToArray();
        Assert.Equal(esperado, DesencolarTodo(cola));
    }

    [Fact]
    public void Heapify_ArregloVacio_ColaVaciaYUsable()
    {
        var cola = new ColaPrioridad<int, int>(Array.Empty<(int, int)>());

        Assert.True(cola.EstaVacia);
        cola.Encolar(1, 1);
        Assert.Equal(1, cola.Desencolar());
    }

    [Fact]
    public void Heapify_ArregloNulo_LanzaArgumentNull()
    {
        Assert.Throws<ArgumentNullException>(() => new ColaPrioridad<int, int>(((int, int)[])null!));
    }

    [Fact]
    public void Heapify_NoModificaElArregloOriginal()
    {
        var pares = new[] { (3, 3), (1, 1), (2, 2) };

        var cola = new ColaPrioridad<int, int>(pares);
        cola.Desencolar();

        Assert.Equal(new[] { (3, 3), (1, 1), (2, 2) }, pares);
    }

    [Fact]
    public void Heapify_SeguidoDeEncolar_EmpatesRespetanLlegada()
    {
        var cola = new ColaPrioridad<string, int>(new[] { ("arreglo-1", 1), ("arreglo-2", 1) });
        cola.Encolar("encolado-3", 1);

        Assert.Equal("arreglo-1", cola.Desencolar());
        Assert.Equal("arreglo-2", cola.Desencolar());
        Assert.Equal("encolado-3", cola.Desencolar());
    }

    [Fact]
    public void Encolar_1000Elementos_CreceYConservaOrden()
    {
        var cola = new ColaPrioridad<int, int>();
        for (int i = 999; i >= 0; i--)
        {
            cola.Encolar(i, i);
        }

        Assert.Equal(1000, cola.Contar);
        Assert.Equal(Enumerable.Range(0, 1000).ToArray(), DesencolarTodo(cola));
    }

    [Fact]
    public void EncolarYDesencolar_Intercalados_MantienenPropiedadDeMonticulo()
    {
        var cola = new ColaPrioridad<int, int>();
        var referencia = new PriorityQueue<int, int>(); // nativo, solo como oraculo
        var azar = new Random(SemillaFija);
        for (int paso = 0; paso < 20_000; paso++)
        {
            if (cola.EstaVacia || azar.Next(3) != 0)
            {
                int v = azar.Next(1000);
                cola.Encolar(v, v);
                referencia.Enqueue(v, v);
            }
            else
            {
                Assert.Equal(referencia.Dequeue(), cola.Desencolar());
            }

            Assert.Equal(referencia.Count, cola.Contar);
        }
    }

    [Fact]
    public void Limpiar_ConElementos_QuedaVaciaYReutilizable()
    {
        var cola = new ColaPrioridad<int, int>();
        cola.Encolar(1, 1);
        cola.Encolar(2, 2);

        cola.Limpiar();

        Assert.True(cola.EstaVacia);
        Assert.Throws<EstructuraVaciaException>(() => cola.VerFrente());
        cola.Encolar(5, 5);
        Assert.Equal(5, cola.Desencolar());
    }

    [Fact]
    public void Encolar_PrioridadPersonalizadaConComparador_OrdenaSegunComparador()
    {
        // Prioridad tipo string ordenada por longitud.
        var cola = new ColaPrioridad<int, string>(Comparer<string>.Create((a, b) => a.Length.CompareTo(b.Length)));
        cola.Encolar(3, "ccc");
        cola.Encolar(1, "a");
        cola.Encolar(2, "bb");

        Assert.Equal(new[] { 1, 2, 3 }, DesencolarTodo(cola));
    }
}
