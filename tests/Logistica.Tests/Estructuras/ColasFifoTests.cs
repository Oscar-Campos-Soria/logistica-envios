using System.Runtime.CompilerServices;
using Logistica.Estructuras.Contratos;
using Logistica.Estructuras.Excepciones;
using Logistica.Estructuras.Lineales;

namespace Logistica.Tests.Estructuras;

/// <summary>Contrato FIFO comun a <see cref="ColaCircular{T}"/> y <see cref="ColaEnlazada{T}"/>.</summary>
public abstract class ColaFifoContratoTests
{
    /// <summary>Crea una cola vacia con espacio para al menos <paramref name="capacidad"/> elementos.</summary>
    protected abstract ICola<T> Crear<T>(int capacidad);

    [Fact]
    public void Nueva_SinElementos_VaciaYLanzaAlLeer()
    {
        ICola<int> cola = Crear<int>(4);

        Assert.True(cola.EstaVacia);
        Assert.Equal(0, cola.Contar);
        Assert.Throws<EstructuraVaciaException>(() => cola.Desencolar());
        Assert.Throws<EstructuraVaciaException>(() => cola.VerFrente());
        Assert.False(cola.IntentarDesencolar(out _));
        Assert.Empty(cola);
    }

    [Fact]
    public void UnElemento_VerFrenteNoLoRetiraYDesencolarSi()
    {
        ICola<string> cola = Crear<string>(1);
        cola.Encolar("a");

        Assert.Equal("a", cola.VerFrente());
        Assert.Equal(1, cola.Contar);
        Assert.Equal("a", cola.Desencolar());
        Assert.True(cola.EstaVacia);
        Assert.Throws<EstructuraVaciaException>(() => cola.Desencolar());
    }

    [Fact]
    public void Desencolar_10000Elementos_OrdenFifo()
    {
        const int n = 10_000;
        ICola<int> cola = Crear<int>(n);
        for (int i = 0; i < n; i++)
        {
            cola.Encolar(i);
        }

        Assert.Equal(n, cola.Contar);
        for (int i = 0; i < n; i++)
        {
            Assert.Equal(i, cola.Desencolar());
        }

        Assert.True(cola.EstaVacia);
    }

    [Fact]
    public void EncolarYDesencolarIntercalados_IgualQueColaNativa()
    {
        ICola<int> cola = Crear<int>(64);
        var oraculo = new Queue<int>(); // nativo: solo en pruebas
        var azar = new Random(20261129);
        for (int paso = 0; paso < 20_000; paso++)
        {
            if (oraculo.Count < 64 && (oraculo.Count == 0 || azar.Next(2) == 0))
            {
                cola.Encolar(paso);
                oraculo.Enqueue(paso);
            }
            else
            {
                Assert.True(cola.IntentarDesencolar(out int valor));
                Assert.Equal(oraculo.Dequeue(), valor);
            }

            Assert.Equal(oraculo.Count, cola.Contar);
        }
    }

    [Fact]
    public void Vaciar_YVolverAEncolar_FuncionaComoNueva()
    {
        ICola<int> cola = Crear<int>(3);
        cola.Encolar(1);
        cola.Desencolar();

        cola.Encolar(2);
        cola.Encolar(3);

        Assert.Equal(new[] { 2, 3 }, cola);
        Assert.Equal(2, cola.VerFrente());
    }

    [Fact]
    public void Limpiar_ConElementos_QuedaVaciaYReutilizable()
    {
        ICola<int> cola = Crear<int>(3);
        cola.Encolar(1);
        cola.Encolar(2);

        cola.Limpiar();

        Assert.True(cola.EstaVacia);
        Assert.Throws<EstructuraVaciaException>(() => cola.VerFrente());
        cola.Encolar(9);
        Assert.Equal(9, cola.Desencolar());
    }

    [Fact]
    public void Foreach_RecorreDelFrenteAlFinalSinRetirar()
    {
        ICola<int> cola = Crear<int>(3);
        cola.Encolar(1);
        cola.Encolar(2);
        cola.Encolar(3);

        Assert.Equal(new[] { 1, 2, 3 }, cola);
        Assert.Equal(3, cola.Contar);
    }

    [Fact]
    public void Foreach_ModificarDuranteRecorrido_LanzaInvalidOperation()
    {
        ICola<int> cola = Crear<int>(4);
        cola.Encolar(1);
        cola.Encolar(2);

        Assert.Throws<InvalidOperationException>(() =>
        {
            foreach (int _ in cola)
            {
                cola.Desencolar();
            }
        });
    }

    [Fact]
    public void Encolar_ValorNulo_SePermite()
    {
        ICola<string?> cola = Crear<string?>(2);
        cola.Encolar(null);

        Assert.Null(cola.Desencolar());
    }

    // ---------- Liberacion de memoria (ver LiberacionMemoriaTests para la explicacion del patron) ----------

    private const int Objetos = 8;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference[] EncolarObjetos(ICola<object> cola)
    {
        var referencias = new WeakReference[Objetos];
        for (int i = 0; i < Objetos; i++)
        {
            var objeto = new object();
            cola.Encolar(objeto);
            referencias[i] = new WeakReference(objeto);
        }

        return referencias;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void DesencolarYDescartar(ICola<object> cola, int veces)
    {
        for (int i = 0; i < veces; i++)
        {
            cola.Desencolar();
        }
    }

    [Fact]
    public void Desencolar_NoRetieneReferencias()
    {
        ICola<object> cola = Crear<object>(Objetos + 1);
        WeakReference[] retirados = EncolarObjetos(cola);
        var ancla = new object(); // queda al final: control positivo
        cola.Encolar(ancla);
        WeakReference controlVivo = new(ancla);

        DesencolarYDescartar(cola, Objetos);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        foreach (WeakReference r in retirados)
        {
            Assert.False(r.IsAlive, "La cola retiene la referencia de un elemento ya desencolado.");
        }

        Assert.True(controlVivo.IsAlive);
        GC.KeepAlive(cola);
    }

    [Fact]
    public void Limpiar_NoRetieneReferencias()
    {
        ICola<object> cola = Crear<object>(Objetos);
        WeakReference[] retirados = EncolarObjetos(cola);

        cola.Limpiar();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        foreach (WeakReference r in retirados)
        {
            Assert.False(r.IsAlive);
        }

        GC.KeepAlive(cola);
    }
}

public class ColaCircularContratoTests : ColaFifoContratoTests
{
    protected override ICola<T> Crear<T>(int capacidad) => new ColaCircular<T>(capacidad);
}

public class ColaEnlazadaContratoTests : ColaFifoContratoTests
{
    protected override ICola<T> Crear<T>(int capacidad) => new ColaEnlazada<T>();
}

public class ColaCircularTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_CapacidadNoPositiva_LanzaArgumentOutOfRange(int capacidad)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ColaCircular<int>(capacidad));
    }

    [Fact]
    public void Encolar_ColaLlena_LanzaDesbordamientoYNoModifica()
    {
        var cola = new ColaCircular<int>(3);
        cola.Encolar(1);
        cola.Encolar(2);
        cola.Encolar(3);

        Assert.True(cola.EstaLlena);
        Assert.Throws<DesbordamientoException>(() => cola.Encolar(4));
        Assert.Equal(3, cola.Contar);
        Assert.Equal(new[] { 1, 2, 3 }, cola);
    }

    [Fact]
    public void VueltaCompleta_LlenarVaciarParcialYRellenar_ConservaFifo()
    {
        var cola = new ColaCircular<int>(5);
        for (int i = 1; i <= 5; i++)
        {
            cola.Encolar(i); // [1 2 3 4 5], final da la vuelta a 0
        }

        Assert.Equal(1, cola.Desencolar());
        Assert.Equal(2, cola.Desencolar());
        Assert.Equal(3, cola.Desencolar());

        cola.Encolar(6); // ocupa las casillas 0, 1 y 2 (las que se liberaron)
        cola.Encolar(7);
        cola.Encolar(8);

        Assert.True(cola.EstaLlena);
        Assert.Equal(5, cola.Capacidad); // nunca crecio
        Assert.Equal(new[] { 4, 5, 6, 7, 8 }, cola);
        for (int esperado = 4; esperado <= 8; esperado++)
        {
            Assert.Equal(esperado, cola.Desencolar());
        }

        Assert.True(cola.EstaVacia);
    }

    [Fact]
    public void MuchasVueltas_1000CiclosDeLlenadoParcial_IgualQueColaNativa()
    {
        var cola = new ColaCircular<int>(7);
        var oraculo = new Queue<int>();
        int siguiente = 0;
        for (int ciclo = 0; ciclo < 1_000; ciclo++)
        {
            while (!cola.EstaLlena)
            {
                cola.Encolar(siguiente);
                oraculo.Enqueue(siguiente++);
            }

            for (int k = 0; k < 4; k++) // vacia parcialmente: los indices avanzan y dan la vuelta
            {
                Assert.Equal(oraculo.Dequeue(), cola.Desencolar());
            }

            Assert.Equal(oraculo.ToArray(), cola.ToArray());
        }
    }

    [Fact]
    public void Limpiar_DespuesDeDarLaVuelta_ReiniciaIndices()
    {
        var cola = new ColaCircular<int>(3);
        cola.Encolar(1);
        cola.Encolar(2);
        cola.Desencolar();
        cola.Encolar(3);
        cola.Encolar(4); // dio la vuelta

        cola.Limpiar();
        cola.Encolar(10);
        cola.Encolar(11);
        cola.Encolar(12);

        Assert.Equal(new[] { 10, 11, 12 }, cola);
    }

    [Fact]
    public void CapacidadUno_AlternarEncolarYDesencolar()
    {
        var cola = new ColaCircular<int>(1);
        for (int i = 0; i < 10; i++)
        {
            cola.Encolar(i);
            Assert.True(cola.EstaLlena);
            Assert.Throws<DesbordamientoException>(() => cola.Encolar(-1));
            Assert.Equal(i, cola.Desencolar());
        }
    }

    [Fact]
    public void Casillas_TrasDarLaVuelta_MuestranLasPosicionesRealesFrenteYFinal()
    {
        var cola = new ColaCircular<string>(5);
        foreach (string p in new[] { "P1", "P2", "P3", "P4", "P5" })
        {
            cola.Encolar(p);
        }

        Assert.Equal((0, 0), (cola.IndiceFrente, cola.IndiceFinal)); // llena: final dio la vuelta a 0
        cola.Desencolar();
        cola.Desencolar();
        cola.Encolar("P6");

        Assert.Equal(new[] { "P6", null, "P3", "P4", "P5" }, cola.Casillas()); // la casilla liberada queda en default
        Assert.Equal((2, 1), (cola.IndiceFrente, cola.IndiceFinal));
    }

    [Fact]
    public void Casillas_EsUnaCopia_ModificarlaNoAlteraLaCola()
    {
        var cola = new ColaCircular<int>(2);
        cola.Encolar(7);

        cola.Casillas()[0] = 99;

        Assert.Equal(new[] { 7, 0 }, cola.Casillas());
        Assert.Equal(7, cola.Desencolar());
    }
}
