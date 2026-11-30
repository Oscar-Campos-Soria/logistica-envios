using Logistica.Dominio.Entidades;
using Logistica.Dominio.Enumeraciones;
using Logistica.Estructuras.Excepciones;
using Logistica.Servicios.Catalogo;
using Logistica.Tests.Dominio;

namespace Logistica.Tests.Servicios;

public class CatalogoTests
{
    private static Paquete P(int n, double peso = 5) => Fabrica.Paquete(n, peso);

    private static void AssertIndicesSincronizados(ServicioCatalogo catalogo)
    {
        (int hash, int avl, int registro) = catalogo.TamanosDeIndices();
        Assert.Equal(catalogo.Contar, hash);
        Assert.Equal(hash, avl);
        Assert.Equal(hash, registro);
        catalogo.ValidarIndiceOrdenado();
    }

    [Fact]
    public void CatalogoVacio_ConsultasNoEncuentranNada()
    {
        var catalogo = new ServicioCatalogo();

        Assert.Equal(0, catalogo.Contar);
        Assert.Empty(catalogo.ListarOrdenado());
        Assert.Empty(catalogo.BuscarRango("GUIA-000000", "GUIA-999999"));
        Assert.False(catalogo.IntentarObtenerPorGuia("GUIA-000001", out _));
        Assert.Throws<ClaveNoEncontradaException>(() => catalogo.ObtenerPorGuia("GUIA-000001"));
        Assert.Throws<ClaveNoEncontradaException>(() => catalogo.BuscarSecuencial("GUIA-000001"));
        Assert.False(catalogo.Eliminar("GUIA-000001"));
    }

    [Fact]
    public void Registrar_LasTresBusquedasDevuelvenLaMismaInstancia()
    {
        var catalogo = new ServicioCatalogo();
        Paquete paquete = P(7);

        catalogo.Registrar(paquete);

        Assert.Same(paquete, catalogo.ObtenerPorGuia("GUIA-000007"));
        Assert.Same(paquete, catalogo.BuscarSecuencial("GUIA-000007"));
        Assert.True(catalogo.IntentarObtenerPorGuia("GUIA-000007", out Paquete? encontrado));
        Assert.Same(paquete, encontrado);
        AssertIndicesSincronizados(catalogo);
    }

    [Fact]
    public void Registrar_GuiaDuplicada_LanzaYNoModificaNingunIndice()
    {
        var catalogo = new ServicioCatalogo();
        Paquete original = P(1);
        catalogo.Registrar(original);

        Assert.Throws<ClaveDuplicadaException>(() => catalogo.Registrar(P(1, 99)));

        Assert.Equal(1, catalogo.Contar);
        Assert.Same(original, catalogo.ObtenerPorGuia("GUIA-000001"));
        AssertIndicesSincronizados(catalogo);
    }

    [Fact]
    public void ArgumentosNulos_LanzanArgumentNull()
    {
        var catalogo = new ServicioCatalogo();

        Assert.Throws<ArgumentNullException>(() => catalogo.Registrar(null!));
        Assert.Throws<ArgumentNullException>(() => catalogo.ObtenerPorGuia(null!));
        Assert.Throws<ArgumentNullException>(() => catalogo.BuscarSecuencial(null!));
        Assert.Throws<ArgumentNullException>(() => catalogo.Eliminar(null!));
    }

    [Fact]
    public void ListarOrdenado_DevuelvePorGuiaAunqueSeRegistrenDesordenadas()
    {
        var catalogo = new ServicioCatalogo();
        foreach (int n in new[] { 30, 10, 20, 5 })
        {
            catalogo.Registrar(P(n));
        }

        Assert.Equal(new[] { "GUIA-000005", "GUIA-000010", "GUIA-000020", "GUIA-000030" }, catalogo.ListarOrdenado().Select(p => p.NumeroGuia).ToArray());
        Assert.Equal(new[] { "GUIA-000030", "GUIA-000010", "GUIA-000020", "GUIA-000005" }, catalogo.ListarEnOrdenDeRegistro().Select(p => p.NumeroGuia).ToArray());
    }

    [Fact]
    public void BuscarRango_InclusivoConLimitesExistentesYAusentes()
    {
        var catalogo = new ServicioCatalogo();
        for (int n = 1; n <= 50; n++)
        {
            catalogo.Registrar(P(n));
        }

        Assert.Equal(new[] { "GUIA-000010", "GUIA-000011", "GUIA-000012" }, catalogo.BuscarRango("GUIA-000010", "GUIA-000012").Select(p => p.NumeroGuia).ToArray());
        Assert.Equal(50, catalogo.BuscarRango("GUIA-000000", "GUIA-999999").Length);
        Assert.Empty(catalogo.BuscarRango("GUIA-000051", "GUIA-000099")); // rango sin resultados
        Assert.Throws<ArgumentOutOfRangeException>(() => catalogo.BuscarRango("GUIA-000020", "GUIA-000010"));
    }

    [Fact]
    public void Eliminar_QuitaDeLosTresIndices()
    {
        var catalogo = new ServicioCatalogo();
        catalogo.Registrar(P(1));
        catalogo.Registrar(P(2));
        catalogo.Registrar(P(3));

        Assert.True(catalogo.Eliminar("GUIA-000002"));
        Assert.False(catalogo.Eliminar("GUIA-000002"));

        Assert.False(catalogo.IntentarObtenerPorGuia("GUIA-000002", out _));
        Assert.Throws<ClaveNoEncontradaException>(() => catalogo.BuscarSecuencial("GUIA-000002"));
        Assert.Equal(new[] { "GUIA-000001", "GUIA-000003" }, catalogo.ListarOrdenado().Select(p => p.NumeroGuia).ToArray());
        AssertIndicesSincronizados(catalogo);
    }

    /// <summary>Comparador que falla al tocar una guia concreta: simula una falla del segundo indice.</summary>
    private sealed class ComparadorQueFalla : IComparer<string>
    {
        private readonly string _guia;

        public ComparadorQueFalla(string guia)
        {
            _guia = guia;
        }

        public int Compare(string? x, string? y)
        {
            if (x == _guia || y == _guia)
            {
                throw new InvalidOperationException($"Falla simulada del indice ordenado con {_guia}");
            }

            return string.CompareOrdinal(x, y);
        }
    }

    [Fact]
    public void Registrar_FallaEnElIndiceOrdenado_DeshaceLaInsercionEnLaTablaHash()
    {
        var catalogo = new ServicioCatalogo(new ComparadorQueFalla("GUIA-000002"));
        catalogo.Registrar(P(1));

        Assert.Throws<InvalidOperationException>(() => catalogo.Registrar(P(2)));

        Assert.False(catalogo.IntentarObtenerPorGuia("GUIA-000002", out _)); // la tabla hash se revirtio
        Assert.Equal(1, catalogo.Contar);
        AssertIndicesSincronizados(catalogo);
        catalogo.Registrar(P(3)); // el catalogo sigue funcionando
        Assert.Equal(2, catalogo.Contar);
    }

    [Fact]
    public void Propiedad_5000OperacionesAleatorias_LosTresIndicesCoinciden()
    {
        var catalogo = new ServicioCatalogo();
        var oraculo = new Dictionary<string, Paquete>(); // nativo: solo en pruebas
        var azar = new Random(20261129);
        for (int paso = 1; paso <= 5_000; paso++)
        {
            int n = azar.Next(1, 800);
            string guia = $"GUIA-{n:D6}";
            switch (azar.Next(4))
            {
                case 0:
                case 1:
                    Paquete paquete = P(n, azar.Next(1, 100));
                    if (oraculo.ContainsKey(guia))
                    {
                        Assert.Throws<ClaveDuplicadaException>(() => catalogo.Registrar(paquete));
                    }
                    else
                    {
                        catalogo.Registrar(paquete);
                        oraculo.Add(guia, paquete);
                    }

                    break;
                case 2:
                    Assert.Equal(oraculo.Remove(guia), catalogo.Eliminar(guia));
                    break;
                default:
                    bool existe = oraculo.TryGetValue(guia, out Paquete? esperado);
                    Assert.Equal(existe, catalogo.IntentarObtenerPorGuia(guia, out Paquete? real));
                    if (existe)
                    {
                        Assert.Same(esperado, real);
                        Assert.Same(esperado, catalogo.BuscarSecuencial(guia));
                    }

                    break;
            }

            Assert.Equal(oraculo.Count, catalogo.Contar);
            if (paso % 500 == 0)
            {
                AssertIndicesSincronizados(catalogo);
                string[] ordenadas = oraculo.Keys.Order(StringComparer.Ordinal).ToArray();
                Assert.Equal(ordenadas, catalogo.ListarOrdenado().Select(p => p.NumeroGuia).ToArray());
                Assert.Equal(ordenadas, catalogo.ListarEnOrdenDeRegistro().Select(p => p.NumeroGuia).Order(StringComparer.Ordinal).ToArray());
            }
        }
    }

    [Fact]
    public void ObtenerPorGuia_Express_ConservaTodosLosDatos()
    {
        var catalogo = new ServicioCatalogo();
        var paquete = new Paquete("GUIA-1234567890", 12.5, "25790", Prioridad.Express, 3);
        catalogo.Registrar(paquete);

        Paquete encontrado = catalogo.ObtenerPorGuia("GUIA-1234567890");

        Assert.Equal(12.5, encontrado.PesoKg);
        Assert.Equal(Prioridad.Express, encontrado.Prioridad);
    }
}
