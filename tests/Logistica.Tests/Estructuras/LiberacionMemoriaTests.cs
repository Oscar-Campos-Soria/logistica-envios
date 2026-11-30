using System.Runtime.CompilerServices;
using Logistica.Estructuras.Contratos;
using Logistica.Estructuras.Lineales;
using Logistica.Estructuras.NoLineales;
using Logistica.Estructuras.NoLineales.Arboles;
using Logistica.Estructuras.NoLineales.Hash;

namespace Logistica.Tests.Estructuras;

/// <summary>
/// PROPOSITO: demostrar que las estructuras NO retienen referencias a los objetos que ya salieron
/// de ellas (la "liberacion de memoria" en un entorno con recolector de basura). Si una estructura
/// dejara la referencia en una casilla del arreglo interno o en un nodo, el GC no podria recoger el
/// objeto y la WeakReference seguiria viva.
/// </summary>
/// <remarks>
/// Los objetos se crean y se retiran dentro de metodos marcados con NoInlining para que ninguna
/// variable local del metodo de prueba los mantenga vivos: en Debug el JIT extiende la vida de las
/// variables locales hasta el final del metodo, lo que haria la prueba inestable. Cada prueba incluye
/// un control positivo (un objeto que sigue dentro de la estructura debe seguir vivo), para que la
/// prueba no pase "por accidente".
/// </remarks>
public class LiberacionMemoriaTests
{
    private const int Cantidad = 8;

    private static void RecolectarTodo()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    private static void AssertTodasMuertas(WeakReference[] referencias)
    {
        for (int i = 0; i < referencias.Length; i++)
        {
            Assert.False(referencias[i].IsAlive, $"El objeto {i} sigue vivo: la estructura retiene su referencia.");
        }
    }

    // ---------- Pila ----------

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference[] ApilarObjetos(Pila<object> pila)
    {
        var referencias = new WeakReference[Cantidad];
        for (int i = 0; i < Cantidad; i++)
        {
            var objeto = new object();
            pila.Apilar(objeto);
            referencias[i] = new WeakReference(objeto);
        }

        return referencias;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void DesapilarYDescartar(Pila<object> pila, int veces)
    {
        for (int i = 0; i < veces; i++)
        {
            pila.Desapilar();
        }
    }

    [Fact]
    public void Pila_Desapilar_NoRetieneReferencias()
    {
        var pila = new Pila<object>();
        var ancla = new object(); // queda en el fondo: control positivo
        pila.Apilar(ancla);
        WeakReference controlVivo = new(ancla);
        WeakReference[] retirados = ApilarObjetos(pila);

        DesapilarYDescartar(pila, Cantidad);
        RecolectarTodo();

        AssertTodasMuertas(retirados);
        Assert.True(controlVivo.IsAlive);
        Assert.Equal(1, pila.Contar);
        GC.KeepAlive(pila);
    }

    // ---------- ColaPrioridad ----------

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference[] EncolarObjetos(ColaPrioridad<object, int> cola)
    {
        var referencias = new WeakReference[Cantidad];
        for (int i = 0; i < Cantidad; i++)
        {
            var objeto = new object();
            cola.Encolar(objeto, i); // prioridades 0..7: salen antes que el ancla (100)
            referencias[i] = new WeakReference(objeto);
        }

        return referencias;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void DesencolarYDescartar(ColaPrioridad<object, int> cola, int veces)
    {
        for (int i = 0; i < veces; i++)
        {
            cola.Desencolar();
        }
    }

    [Fact]
    public void ColaPrioridad_Desencolar_NoRetieneReferencias()
    {
        var cola = new ColaPrioridad<object, int>();
        var ancla = new object();
        cola.Encolar(ancla, 100);
        WeakReference controlVivo = new(ancla);
        WeakReference[] retirados = EncolarObjetos(cola);

        DesencolarYDescartar(cola, Cantidad);
        RecolectarTodo();

        AssertTodasMuertas(retirados);
        Assert.True(controlVivo.IsAlive);
        Assert.Equal(1, cola.Contar);
        GC.KeepAlive(cola);
    }

    // ---------- ArregloDinamico ----------

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference[] AgregarObjetos(ArregloDinamico<object> arreglo)
    {
        var referencias = new WeakReference[Cantidad];
        for (int i = 0; i < Cantidad; i++)
        {
            var objeto = new object();
            arreglo.Agregar(objeto);
            referencias[i] = new WeakReference(objeto);
        }

        return referencias;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void EliminarAlFinalYDescartar(ArregloDinamico<object> arreglo, int veces)
    {
        for (int i = 0; i < veces; i++)
        {
            arreglo.EliminarEn(arreglo.Contar - 1);
        }
    }

    [Fact]
    public void ArregloDinamico_EliminarEn_NoRetieneReferencias()
    {
        var arreglo = new ArregloDinamico<object>();
        var ancla = new object();
        arreglo.Agregar(ancla);
        WeakReference controlVivo = new(ancla);
        WeakReference[] retirados = AgregarObjetos(arreglo);

        EliminarAlFinalYDescartar(arreglo, Cantidad);
        RecolectarTodo();

        AssertTodasMuertas(retirados);
        Assert.True(controlVivo.IsAlive);
        GC.KeepAlive(arreglo);
    }

    [Fact]
    public void ArregloDinamico_Limpiar_NoRetieneReferencias()
    {
        var arreglo = new ArregloDinamico<object>();
        WeakReference[] retirados = AgregarObjetos(arreglo);

        arreglo.Limpiar();
        RecolectarTodo();

        AssertTodasMuertas(retirados);
        GC.KeepAlive(arreglo);
    }

    // ---------- Diccionarios (TablaHash, ArbolAvl, ArbolBinarioBusqueda) ----------

    private const int ClavesDiccionario = 64;

    /// <summary>Agrega 64 claves con valores objeto; devuelve las WeakReference de las claves PARES (las que se eliminaran).</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference[] LlenarDiccionario(IDiccionario<int, object> diccionario)
    {
        var referencias = new WeakReference[ClavesDiccionario / 2];
        for (int i = 0; i < ClavesDiccionario; i++)
        {
            var valor = new object();
            diccionario.Agregar(i, valor);
            if (i % 2 == 0)
            {
                referencias[i / 2] = new WeakReference(valor);
            }
        }

        return referencias;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference ReferenciaA(IDiccionario<int, object> diccionario, int clave) => new(diccionario.Obtener(clave));

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void EliminarPares(IDiccionario<int, object> diccionario)
    {
        // Elimina claves con 0, 1 y 2 hijos en los arboles y en cabeza/medio/fin de cadena en la tabla.
        for (int i = 0; i < ClavesDiccionario; i += 2)
        {
            Assert.True(diccionario.Eliminar(i));
        }
    }

    public static TheoryData<string> Diccionarios => new() { "TablaHash", "ArbolAvl", "ArbolBinarioBusqueda" };

    [Theory]
    [MemberData(nameof(Diccionarios))]
    public void Diccionario_Eliminar_NoRetieneReferencias(string tipo)
    {
        IDiccionario<int, object> diccionario = tipo switch
        {
            "TablaHash" => new TablaHash<int, object>(cubetasIniciales: 4), // cubetas chicas: cadenas largas y rehash
            "ArbolAvl" => new ArbolAvl<int, object>(),
            _ => new ArbolBinarioBusqueda<int, object>(),
        };
        WeakReference[] eliminados = LlenarDiccionario(diccionario);
        WeakReference controlVivo = ReferenciaA(diccionario, 1); // clave impar: se queda

        EliminarPares(diccionario);
        RecolectarTodo();

        AssertTodasMuertas(eliminados);
        Assert.True(controlVivo.IsAlive);
        Assert.Equal(ClavesDiccionario / 2, diccionario.Contar);
        GC.KeepAlive(diccionario);
    }
}
