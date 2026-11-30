using Logistica.Estructuras.Contratos;
using Logistica.Estructuras.Excepciones;
using Logistica.Estructuras.NoLineales.Arboles;
using Logistica.Estructuras.NoLineales.Hash;

namespace Logistica.Tests.Estructuras;

/// <summary>
/// Prueba de propiedad DIFERENCIAL: la misma secuencia de operaciones aleatorias se aplica A LA VEZ a las
/// tres implementaciones de <see cref="IDiccionario{TClave, TValor}"/> y a un <see cref="Dictionary{TKey, TValue}"/>
/// nativo (oraculo). Tras cada operacion, las cuatro deben dar el mismo resultado.
/// </summary>
/// <remarks>
/// Complementa a <c>DiccionarioContratoTests.Propiedad_20000OperacionesAleatorias_IgualQueDictionaryNativo</c>,
/// que prueba cada implementacion por separado. Aqui ademas se comparan entre si en cada paso.
/// </remarks>
public class DiccionarioPropiedadTests
{
    private const int SemillaFija = 20261129;
    private const int Operaciones = 20_000;
    private const int IntervaloValidacion = 500;

    [Fact]
    public void Propiedad_20000OperacionesSimultaneas_TresImplementacionesIgualQueDictionary()
    {
        var tabla = new TablaHash<int, int>();
        var avl = new ArbolAvl<int, int>();
        var abb = new ArbolBinarioBusqueda<int, int>();
        IDiccionario<int, int>[] implementaciones = { tabla, avl, abb };
        var oraculo = new Dictionary<int, int>(); // nativo: permitido en pruebas
        var azar = new Random(SemillaFija);

        for (int paso = 1; paso <= Operaciones; paso++)
        {
            int clave = azar.Next(3_000); // rango acotado: hay duplicados, eliminaciones reales y fallos de busqueda
            int valor = azar.Next();
            int operacion = azar.Next(4);
            string contexto = $"paso {paso}, operacion {operacion}, clave {clave}";

            switch (operacion)
            {
                case 0: // Agregar
                    bool existia = oraculo.ContainsKey(clave);
                    if (!existia)
                    {
                        oraculo.Add(clave, valor);
                    }

                    foreach (IDiccionario<int, int> d in implementaciones)
                    {
                        if (existia)
                        {
                            Assert.Throws<ClaveDuplicadaException>(() => d.Agregar(clave, valor));
                        }
                        else
                        {
                            d.Agregar(clave, valor);
                        }
                    }

                    break;

                case 1: // Eliminar
                    bool eliminadoEsperado = oraculo.Remove(clave);
                    foreach (IDiccionario<int, int> d in implementaciones)
                    {
                        Assert.True(eliminadoEsperado == d.Eliminar(clave), $"{d.GetType().Name}: Eliminar distinto en {contexto}");
                    }

                    break;

                case 2: // Obtener
                    bool presente = oraculo.TryGetValue(clave, out int esperado);
                    foreach (IDiccionario<int, int> d in implementaciones)
                    {
                        if (presente)
                        {
                            Assert.True(esperado == d.Obtener(clave), $"{d.GetType().Name}: Obtener distinto en {contexto}");
                        }
                        else
                        {
                            Assert.Throws<ClaveNoEncontradaException>(() => d.Obtener(clave));
                        }
                    }

                    break;

                default: // indexador set (inserta o reemplaza)
                    oraculo[clave] = valor;
                    foreach (IDiccionario<int, int> d in implementaciones)
                    {
                        d[clave] = valor;
                    }

                    break;
            }

            foreach (IDiccionario<int, int> d in implementaciones)
            {
                Assert.True(oraculo.Count == d.Contar, $"{d.GetType().Name}: Contar {d.Contar} != {oraculo.Count} en {contexto}");
            }

            if (paso % IntervaloValidacion == 0)
            {
                avl.ValidarInvariantes();
                abb.ValidarInvariantes();
            }
        }

        // Estado final: mismo Contar, mismo conjunto de claves y mismos valores.
        int[] clavesEsperadas = oraculo.Keys.Order().ToArray();
        foreach (IDiccionario<int, int> d in implementaciones)
        {
            Assert.Equal(oraculo.Count, d.Contar);
            Assert.Equal(clavesEsperadas, d.Claves().Order().ToArray());
            foreach (KeyValuePair<int, int> par in oraculo)
            {
                Assert.Equal(par.Value, d[par.Key]);
            }
        }

        // Los arboles, ademas, deben entregar las claves ya ordenadas sin ordenarlas aparte.
        Assert.Equal(clavesEsperadas, avl.Claves());
        Assert.Equal(clavesEsperadas, abb.Claves());
        avl.ValidarInvariantes();
        abb.ValidarInvariantes();
    }
}
