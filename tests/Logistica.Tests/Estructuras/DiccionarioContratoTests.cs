using Logistica.Estructuras.Contratos;
using Logistica.Estructuras.Excepciones;
using Logistica.Estructuras.NoLineales.Arboles;
using Logistica.Estructuras.NoLineales.Hash;

namespace Logistica.Tests.Estructuras;

/// <summary>
/// Pruebas del CONTRATO <see cref="IDiccionario{TClave, TValor}"/>. xUnit ejecuta cada prueba una vez
/// por cada clase derivada, asi las tres implementaciones se validan con exactamente los mismos casos.
/// </summary>
public abstract class DiccionarioContratoTests
{
    private const int SemillaFija = 20261129;

    protected abstract IDiccionario<string, int> CrearConCadenas();

    protected abstract IDiccionario<int, int> CrearConEnteros();

    /// <summary>Indica si <c>Claves()</c> sale ordenada (arboles) o sin orden definido (tabla hash).</summary>
    protected abstract bool ClavesOrdenadas { get; }

    /// <summary>Verifica invariantes internas cuando la implementacion las expone.</summary>
    protected static void ValidarEstructura<TClave, TValor>(IDiccionario<TClave, TValor> diccionario)
        where TClave : notnull
    {
        switch (diccionario)
        {
            case ArbolAvl<TClave, TValor> avl:
                avl.ValidarInvariantes();
                break;
            case ArbolBinarioBusqueda<TClave, TValor> abb:
                abb.ValidarInvariantes();
                break;
        }
    }

    private static string Guia(int numero) => $"GUIA-{numero:D6}";

    [Fact]
    public void Nuevo_SinElementos_VacioYSinClaves()
    {
        IDiccionario<string, int> d = CrearConCadenas();

        Assert.Equal(0, d.Contar);
        Assert.True(d.EstaVacia);
        Assert.Empty(d.Claves());
        Assert.Empty(d.Valores());
        Assert.Empty(d);
    }

    [Fact]
    public void Obtener_DiccionarioVacio_LanzaClaveNoEncontrada()
    {
        IDiccionario<string, int> d = CrearConCadenas();

        Assert.Throws<ClaveNoEncontradaException>(() => d.Obtener("X"));
        Assert.Throws<ClaveNoEncontradaException>(() => d["X"]);
    }

    [Fact]
    public void Agregar_UnElemento_ObtenerLoDevuelve()
    {
        IDiccionario<string, int> d = CrearConCadenas();

        d.Agregar("GUIA-1", 10);

        Assert.Equal(1, d.Contar);
        Assert.False(d.EstaVacia);
        Assert.Equal(10, d.Obtener("GUIA-1"));
        Assert.Equal(10, d["GUIA-1"]);
        ValidarEstructura(d);
    }

    [Fact]
    public void Agregar_ClaveDuplicada_LanzaYConservaValorOriginal()
    {
        IDiccionario<string, int> d = CrearConCadenas();
        d.Agregar("A", 1);
        d.Agregar("B", 2);

        Assert.Throws<ClaveDuplicadaException>(() => d.Agregar("A", 99));
        Assert.Equal(2, d.Contar);
        Assert.Equal(1, d.Obtener("A"));
        ValidarEstructura(d);
    }

    [Fact]
    public void Indexador_AsignarClaveNueva_Inserta()
    {
        IDiccionario<string, int> d = CrearConCadenas();

        d["A"] = 1;

        Assert.Equal(1, d.Contar);
        Assert.Equal(1, d["A"]);
    }

    [Fact]
    public void Indexador_AsignarClaveExistente_ReemplazaSinDuplicar()
    {
        IDiccionario<string, int> d = CrearConCadenas();
        d.Agregar("A", 1);

        d["A"] = 2;

        Assert.Equal(1, d.Contar);
        Assert.Equal(2, d["A"]);
        ValidarEstructura(d);
    }

    [Fact]
    public void IntentarObtener_ConYSinClave_DevuelveBool()
    {
        IDiccionario<string, int> d = CrearConCadenas();
        d.Agregar("A", 1);

        Assert.True(d.IntentarObtener("A", out int valor));
        Assert.Equal(1, valor);
        Assert.False(d.IntentarObtener("Z", out _));
    }

    [Fact]
    public void Contiene_ConYSinClave_DevuelveBool()
    {
        IDiccionario<string, int> d = CrearConCadenas();
        d.Agregar("A", 1);

        Assert.True(d.Contiene("A"));
        Assert.False(d.Contiene("a")); // igualdad ordinal por defecto
        Assert.False(d.Contiene("Z"));
    }

    [Fact]
    public void Eliminar_ClaveExistente_DevuelveTrueYYaNoEsta()
    {
        IDiccionario<string, int> d = CrearConCadenas();
        d.Agregar("A", 1);
        d.Agregar("B", 2);
        d.Agregar("C", 3);

        Assert.True(d.Eliminar("B"));

        Assert.Equal(2, d.Contar);
        Assert.False(d.Contiene("B"));
        Assert.Throws<ClaveNoEncontradaException>(() => d.Obtener("B"));
        Assert.Equal(1, d["A"]);
        Assert.Equal(3, d["C"]);
        ValidarEstructura(d);
    }

    [Fact]
    public void Eliminar_ClaveInexistente_DevuelveFalseYNoModifica()
    {
        IDiccionario<string, int> d = CrearConCadenas();
        d.Agregar("A", 1);

        Assert.False(d.Eliminar("Z"));
        Assert.Equal(1, d.Contar);
    }

    [Fact]
    public void Eliminar_DiccionarioVacio_DevuelveFalse()
    {
        Assert.False(CrearConCadenas().Eliminar("A"));
    }

    [Fact]
    public void Eliminar_DosVecesLaMismaClave_SegundaDevuelveFalse()
    {
        IDiccionario<string, int> d = CrearConCadenas();
        d.Agregar("A", 1);

        Assert.True(d.Eliminar("A"));
        Assert.False(d.Eliminar("A"));
        Assert.True(d.EstaVacia);
    }

    [Fact]
    public void Eliminar_TodasLasClaves_QuedaVacioYReutilizable()
    {
        IDiccionario<string, int> d = CrearConCadenas();
        for (int i = 0; i < 100; i++)
        {
            d.Agregar(Guia(i), i);
        }

        for (int i = 0; i < 100; i++)
        {
            Assert.True(d.Eliminar(Guia(i)));
            ValidarEstructura(d);
        }

        Assert.True(d.EstaVacia);
        d.Agregar("NUEVA", 1);
        Assert.Equal(1, d["NUEVA"]);
    }

    [Fact]
    public void Operaciones_ClaveNula_LanzanArgumentNull()
    {
        IDiccionario<string, int> d = CrearConCadenas();
        d.Agregar("A", 1);
        string nula = null!;

        Assert.Throws<ArgumentNullException>(() => d.Agregar(nula, 1));
        Assert.Throws<ArgumentNullException>(() => d.Obtener(nula));
        Assert.Throws<ArgumentNullException>(() => d[nula]);
        Assert.Throws<ArgumentNullException>(() => d[nula] = 1);
        Assert.Throws<ArgumentNullException>(() => d.IntentarObtener(nula, out _));
        Assert.Throws<ArgumentNullException>(() => d.Contiene(nula));
        Assert.Throws<ArgumentNullException>(() => d.Eliminar(nula));
        Assert.Equal(1, d.Contar);
    }

    [Fact]
    public void Agregar_ValorNulo_SePermite()
    {
        IDiccionario<string, string?> d = CrearConCadenas() switch
        {
            TablaHash<string, int> => new TablaHash<string, string?>(),
            ArbolAvl<string, int> => new ArbolAvl<string, string?>(),
            _ => new ArbolBinarioBusqueda<string, string?>(),
        };

        d.Agregar("A", null);

        Assert.True(d.IntentarObtener("A", out string? valor));
        Assert.Null(valor);
    }

    [Fact]
    public void ClavesYValores_CorrespondenPorPosicion()
    {
        IDiccionario<string, int> d = CrearConCadenas();
        for (int i = 0; i < 50; i++)
        {
            d.Agregar(Guia(i), i * 10);
        }

        string[] claves = d.Claves();
        int[] valores = d.Valores();

        Assert.Equal(50, claves.Length);
        Assert.Equal(50, valores.Length);
        for (int i = 0; i < claves.Length; i++)
        {
            Assert.Equal(d[claves[i]], valores[i]);
        }

        if (ClavesOrdenadas)
        {
            Assert.Equal(claves.Order(StringComparer.Ordinal).ToArray(), claves);
        }
    }

    [Fact]
    public void Foreach_DevuelveTodosLosParesEnElOrdenDeClaves()
    {
        IDiccionario<string, int> d = CrearConCadenas();
        d.Agregar("B", 2);
        d.Agregar("A", 1);
        d.Agregar("C", 3);

        ParClaveValor<string, int>[] pares = d.ToArray();

        Assert.Equal(d.Claves(), pares.Select(p => p.Clave).ToArray());
        Assert.Equal(d.Valores(), pares.Select(p => p.Valor).ToArray());
    }

    [Fact]
    public void Foreach_AgregarDuranteRecorrido_LanzaInvalidOperation()
    {
        IDiccionario<string, int> d = CrearConCadenas();
        d.Agregar("A", 1);
        d.Agregar("B", 2);

        Assert.Throws<InvalidOperationException>(() =>
        {
            foreach (ParClaveValor<string, int> par in d)
            {
                d[par.Clave + "x"] = 0;
            }
        });
    }

    [Fact]
    public void Foreach_EliminarDuranteRecorrido_LanzaInvalidOperation()
    {
        IDiccionario<string, int> d = CrearConCadenas();
        d.Agregar("A", 1);
        d.Agregar("B", 2);

        Assert.Throws<InvalidOperationException>(() =>
        {
            foreach (ParClaveValor<string, int> par in d)
            {
                d.Eliminar(par.Clave);
            }
        });
    }

    [Fact]
    public void Limpiar_ConElementos_QuedaVacioYReutilizable()
    {
        IDiccionario<string, int> d = CrearConCadenas();
        d.Agregar("A", 1);
        d.Agregar("B", 2);

        d.Limpiar();

        Assert.True(d.EstaVacia);
        Assert.False(d.Contiene("A"));
        Assert.Empty(d);
        d.Agregar("A", 5);
        Assert.Equal(5, d["A"]);
        ValidarEstructura(d);
    }

    [Fact]
    public void Agregar_10000GuiasConsecutivas_TodasRecuperables()
    {
        IDiccionario<string, int> d = CrearConCadenas();
        for (int i = 1; i <= 10_000; i++)
        {
            d.Agregar(Guia(i), i);
        }

        Assert.Equal(10_000, d.Contar);
        for (int i = 1; i <= 10_000; i++)
        {
            Assert.Equal(i, d[Guia(i)]);
        }

        Assert.False(d.Contiene(Guia(0)));
        Assert.False(d.Contiene(Guia(10_001)));
        ValidarEstructura(d);
    }

    [Fact]
    public void Propiedad_20000OperacionesAleatorias_IgualQueDictionaryNativo()
    {
        IDiccionario<int, int> d = CrearConEnteros();
        var oraculo = new Dictionary<int, int>(); // nativo, solo como referencia
        var azar = new Random(SemillaFija);
        for (int paso = 0; paso < 20_000; paso++)
        {
            int clave = azar.Next(2_000); // rango chico: muchas colisiones de clave (duplicados y eliminaciones reales)
            switch (azar.Next(4))
            {
                case 0:
                    if (oraculo.ContainsKey(clave))
                    {
                        Assert.Throws<ClaveDuplicadaException>(() => d.Agregar(clave, paso));
                    }
                    else
                    {
                        d.Agregar(clave, paso);
                        oraculo.Add(clave, paso);
                    }

                    break;
                case 1:
                    d[clave] = paso;
                    oraculo[clave] = paso;
                    break;
                case 2:
                    Assert.Equal(oraculo.Remove(clave), d.Eliminar(clave));
                    break;
                default:
                    Assert.Equal(oraculo.TryGetValue(clave, out int esperado), d.IntentarObtener(clave, out int obtenido));
                    if (oraculo.ContainsKey(clave))
                    {
                        Assert.Equal(esperado, obtenido);
                    }

                    break;
            }

            Assert.Equal(oraculo.Count, d.Contar);
            if (paso % 1_000 == 0)
            {
                ValidarEstructura(d);
            }
        }

        ValidarEstructura(d);
        Assert.Equal(oraculo.Keys.Order().ToArray(), d.Claves().Order().ToArray());
        foreach (KeyValuePair<int, int> par in oraculo)
        {
            Assert.Equal(par.Value, d[par.Key]);
        }
    }
}

public class TablaHashContratoTests : DiccionarioContratoTests
{
    protected override bool ClavesOrdenadas => false;

    protected override IDiccionario<string, int> CrearConCadenas() => new TablaHash<string, int>();

    protected override IDiccionario<int, int> CrearConEnteros() => new TablaHash<int, int>();
}

public class ArbolAvlContratoTests : DiccionarioContratoTests
{
    protected override bool ClavesOrdenadas => true;

    protected override IDiccionario<string, int> CrearConCadenas() => new ArbolAvl<string, int>();

    protected override IDiccionario<int, int> CrearConEnteros() => new ArbolAvl<int, int>();
}

public class ArbolBinarioBusquedaContratoTests : DiccionarioContratoTests
{
    protected override bool ClavesOrdenadas => true;

    protected override IDiccionario<string, int> CrearConCadenas() => new ArbolBinarioBusqueda<string, int>();

    protected override IDiccionario<int, int> CrearConEnteros() => new ArbolBinarioBusqueda<int, int>();
}
