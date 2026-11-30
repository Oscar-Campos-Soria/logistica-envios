using Logistica.Dominio.Entidades;
using Logistica.Dominio.Enumeraciones;
using Logistica.Estructuras.Contratos;
using Logistica.Estructuras.Excepciones;
using Logistica.Estructuras.NoLineales.Grafos;
using Logistica.Servicios.Ruteo;
using Xunit.Abstractions;

namespace Logistica.Tests.Servicios;

public class RedLogisticaTests
{
    private static NodoDistribucion N(string codigo, TipoNodo tipo = TipoNodo.Domicilio) => new(codigo, $"Nodo {codigo}", tipo, "25700");

    [Fact]
    public void RedEjemplo_TieneLosNodosYAristasEsperados()
    {
        RedLogistica red = RedEjemplo.Crear();
        NodoDistribucion[] nodos = red.Nodos();

        Assert.Equal(18, red.CantidadNodos);
        Assert.Equal(2, nodos.Count(n => n.Tipo == TipoNodo.AlmacenCentral));
        Assert.Equal(4, nodos.Count(n => n.Tipo == TipoNodo.CentroAcopio));
        Assert.Equal(12, nodos.Count(n => n.Tipo == TipoNodo.Domicilio));
        Assert.Equal(45, red.CantidadAristas); // 20 calles de doble sentido (40 aristas) + 5 de un sentido
        Assert.Equal("ALM-01", nodos[0].Codigo);
    }

    [Fact]
    public void RedEjemplo_DistanciasRealistasEntre05Y25Km()
    {
        RedLogistica red = RedEjemplo.Crear();
        foreach (NodoDistribucion nodo in red.Nodos())
        {
            foreach (string vecino in red.Grafo.Vecinos(nodo.Codigo))
            {
                Assert.InRange(red.Grafo.ObtenerPeso(nodo.Codigo, vecino), 0.5, 25.0);
            }
        }
    }

    [Fact]
    public void Constructor_ConexionANodoInexistente_LanzaClaveNoEncontradaConElCodigo()
    {
        var ex = Assert.Throws<ClaveNoEncontradaException>(() =>
            new RedLogistica(new[] { N("A") }, new[] { new ConexionVial("A", "FANTASMA", 1, false) }));

        Assert.Contains("FANTASMA", ex.Message);
    }

    [Fact]
    public void AgregarConexion_NodoInexistente_NoModificaLaRed()
    {
        var red = new RedLogistica(new[] { N("A"), N("B") }, Array.Empty<ConexionVial>());
        int version = red.Version;

        var ex = Assert.Throws<ClaveNoEncontradaException>(() => red.AgregarConexion(new ConexionVial("X", "A", 1, true)));

        Assert.Contains("'X'", ex.Message);
        Assert.Equal(version, red.Version);
        Assert.Equal(0, red.CantidadAristas);
    }

    [Fact]
    public void AgregarNodo_Duplicado_LanzaClaveDuplicada()
    {
        var red = new RedLogistica();
        red.AgregarNodo(N("A"));

        Assert.Throws<ClaveDuplicadaException>(() => red.AgregarNodo(N("A")));
        Assert.Equal(1, red.CantidadNodos);
    }

    [Fact]
    public void Version_AumentaSoloConCambiosEfectivos()
    {
        var red = new RedLogistica();
        Assert.Equal(0, red.Version);

        red.AgregarNodo(N("A"));
        red.AgregarNodo(N("B"));
        Assert.Equal(2, red.Version);

        red.AgregarConexion(new ConexionVial("A", "B", 3, dobleSentido: true));
        Assert.Equal(3, red.Version);
        Assert.Equal(2, red.CantidadAristas);

        Assert.True(red.EliminarConexion("A", "B"));
        Assert.Equal(4, red.Version);
        Assert.True(red.Grafo.ExisteArista("B", "A")); // solo se quito un sentido

        Assert.False(red.EliminarConexion("A", "B")); // ya no existia
        Assert.Equal(4, red.Version);

        Assert.True(red.EliminarConexion("B", "A", ambosSentidos: true));
        Assert.Equal(5, red.Version);
        Assert.Equal(0, red.CantidadAristas);
    }

    [Fact]
    public void ObtenerNodo_InexistenteLanzaYExistenteDevuelveLosDatos()
    {
        RedLogistica red = RedEjemplo.Crear();

        Assert.Equal(TipoNodo.CentroAcopio, red.ObtenerNodo("ACO-03").Tipo);
        Assert.True(red.ContieneNodo("DOM-12"));
        Assert.Throws<ClaveNoEncontradaException>(() => red.ObtenerNodo("DOM-99"));
    }

    [Fact]
    public void Grafo_EsDeSoloLectura()
    {
        RedLogistica red = RedEjemplo.Crear();

        Assert.IsNotType<GrafoPonderado<string>>(red.Grafo);
        Assert.False(red.Grafo is IGrafo<string>);
        Assert.Equal(red.CantidadAristas, red.Grafo.CantidadAristas);
    }

    [Fact]
    public void FormatearMatrizAdyacencia_SeisNodosNoDomicilio_GuionDondeNoHayArista()
    {
        RedLogistica red = RedEjemplo.Crear();

        string tabla = red.FormatearMatrizAdyacencia(RedEjemplo.CodigosNoDomicilio);
        string[] renglones = tabla.Split('\n');

        Assert.Equal(8, renglones.Length); // encabezado + separador + 6 filas
        Assert.Contains("ALM-01 |      0 |     25 |    8.5 |     12 |      - |      -", tabla);
        Assert.Contains("ACO-01 |    8.5 |      - |      0 |      6 |      - |     18", tabla); // ACO-01 -> ACO-04 de un sentido
        Assert.Contains("ACO-04 |      - |   11.5 |      - |      - |      5 |      0", tabla); // y no de regreso
    }

    [Fact]
    public void FormatearMatrizAdyacencia_DemasiadosNodos_LanzaArgumentOutOfRange()
    {
        var red = new RedLogistica();
        for (int i = 0; i < RedLogistica.MaximoNodosEnMatriz + 1; i++)
        {
            red.AgregarNodo(N($"N{i}"));
        }

        Assert.Throws<ArgumentOutOfRangeException>(() => red.FormatearMatrizAdyacencia());
        Assert.Throws<ClaveNoEncontradaException>(() => RedEjemplo.Crear().FormatearMatrizAdyacencia("ALM-01", "NADA"));
    }
}

public class ServicioRuteoTests
{
    private readonly ITestOutputHelper _salida;

    public ServicioRuteoTests(ITestOutputHelper salida)
    {
        _salida = salida;
    }

    private static string[] Codigos(NodoDistribucion[] nodos) => nodos.Select(n => n.Codigo).ToArray();

    private static void AssertTramosContiguos(TramoEntrega[] tramos, string inicio, string fin, double total)
    {
        Assert.Equal(inicio, tramos[0].Desde.Codigo);
        Assert.Equal(fin, tramos[^1].Hacia.Codigo);
        double suma = 0;
        for (int i = 0; i < tramos.Length; i++)
        {
            if (i > 0)
            {
                Assert.Same(tramos[i - 1].Hacia, tramos[i].Desde);
            }

            suma += tramos[i].DistanciaKm;
            Assert.Equal(suma, tramos[i].AcumuladoKm, 9);
        }

        Assert.Equal(total, suma, 9);
    }

    [Fact]
    public void CalcularRuta_Alm01ADom07_RutaMinimaConHojaDeRuta()
    {
        RedLogistica red = RedEjemplo.Crear();
        var ruteo = new ServicioRuteo(red);

        RutaEntrega ruta = ruteo.CalcularRuta("ALM-01", "DOM-07");

        Assert.Equal(new[] { "ALM-01", "ACO-02", "ACO-03", "DOM-05", "DOM-07" }, Codigos(ruta.Camino));
        Assert.Equal(24.0, ruta.DistanciaTotalKm, 9);
        AssertTramosContiguos(ruta.Tramos, "ALM-01", "DOM-07", 24.0);
        Assert.False(ruta.TieneTraza);
        Assert.Equal(string.Empty, ruta.TablaTraza);

        _salida.WriteLine(ruta.FormatearHojaDeRuta());
        _salida.WriteLine(string.Empty);
        _salida.WriteLine("Matriz de adyacencia (km) de los 6 nodos que no son domicilio:");
        _salida.WriteLine(red.FormatearMatrizAdyacencia(RedEjemplo.CodigosNoDomicilio));
        _salida.WriteLine(string.Empty);
        _salida.WriteLine("Matriz de adyacencia (km) de la red completa:");
        _salida.WriteLine(red.FormatearMatrizAdyacencia());
    }

    [Fact]
    public void CalcularRuta_ConTraza_IncluyeLaTablaDeDijkstra()
    {
        var ruteo = new ServicioRuteo(RedEjemplo.Crear());

        RutaEntrega ruta = ruteo.CalcularRuta("ALM-01", "DOM-07", conTraza: true);

        Assert.True(ruta.TieneTraza);
        Assert.Equal("ALM-01", ruta.Traza[0].VerticeExtraido);
        Assert.Contains("Paso", ruta.TablaTraza);
    }

    [Fact]
    public void CalcularRuta_OrigenIgualADestino_CaminoDeUnNodoYDistanciaCero()
    {
        var ruteo = new ServicioRuteo(RedEjemplo.Crear());

        RutaEntrega ruta = ruteo.CalcularRuta("ACO-02", "ACO-02");

        Assert.Equal(new[] { "ACO-02" }, Codigos(ruta.Camino));
        Assert.Equal(0, ruta.DistanciaTotalKm);
        Assert.Empty(ruta.Tramos);
        Assert.Contains("sin tramos", ruta.FormatearHojaDeRuta());
    }

    [Fact]
    public void CalcularRuta_Dom12Inaccesible_CaminoInexistenteNombrandoAmbosNodos()
    {
        var ruteo = new ServicioRuteo(RedEjemplo.Crear());

        var ex = Assert.Throws<CaminoInexistenteException>(() => ruteo.CalcularRuta("ALM-01", RedEjemplo.DomicilioInaccesible));

        Assert.Contains("ALM-01", ex.Message);
        Assert.Contains("Almacen Central Norte", ex.Message);
        Assert.Contains("DOM-12", ex.Message);
        Assert.Contains("Domicilio Periferia", ex.Message);
    }

    [Fact]
    public void Dom12_NadieLlegaAEl_PeroElSiPuedeSalir()
    {
        RedLogistica red = RedEjemplo.Crear();
        var ruteo = new ServicioRuteo(red);

        foreach (NodoDistribucion nodo in red.Nodos())
        {
            if (nodo.Codigo != "DOM-12")
            {
                Assert.Throws<CaminoInexistenteException>(() => ruteo.CalcularRuta(nodo.Codigo, "DOM-12"));
                Assert.True(ruteo.CalcularRuta("ALM-01", nodo.Codigo).DistanciaTotalKm >= 0); // el resto es alcanzable
            }
        }

        RutaEntrega salida = ruteo.CalcularRuta("DOM-12", "ACO-04");
        Assert.Equal(new[] { "DOM-12", "DOM-11", "ACO-04" }, Codigos(salida.Camino));
        Assert.Equal(3.9, salida.DistanciaTotalKm, 9);
    }

    [Fact]
    public void CalcularRuta_NodoInexistente_LanzaClaveNoEncontrada()
    {
        var ruteo = new ServicioRuteo(RedEjemplo.Crear());

        Assert.Throws<ClaveNoEncontradaException>(() => ruteo.CalcularRuta("ALM-99", "DOM-01"));
        Assert.Throws<ClaveNoEncontradaException>(() => ruteo.CalcularRuta("ALM-01", "DOM-99"));
        Assert.Throws<ArgumentNullException>(() => new ServicioRuteo(null!));
    }

    [Fact]
    public void Cache_MismoOrigenReutilizaElResultado()
    {
        var ruteo = new ServicioRuteo(RedEjemplo.Crear());

        ruteo.CalcularRuta("ALM-01", "DOM-07");
        ruteo.CalcularRuta("ALM-01", "DOM-03");
        ruteo.CalcularRuta("ALM-01", "DOM-09");

        Assert.Equal(1, ruteo.CalculosDijkstra);
        Assert.Equal(2, ruteo.AciertosCache);

        ruteo.CalcularRuta("ALM-02", "DOM-01");
        Assert.Equal(2, ruteo.CalculosDijkstra);
        Assert.Equal(2, ruteo.OrigenesEnCache);
    }

    [Fact]
    public void Cache_MilesDeConsultas_NuncaGuardaMasDeUnResultadoPorNodo()
    {
        RedLogistica red = RedEjemplo.Crear();
        var ruteo = new ServicioRuteo(red);
        string[] codigos = red.Grafo.Vertices();
        var azar = new Random(11);

        for (int i = 0; i < 5_000; i++)
        {
            try
            {
                ruteo.CalcularRuta(codigos[azar.Next(codigos.Length)], codigos[azar.Next(codigos.Length)]);
            }
            catch (CaminoInexistenteException)
            {
                // DOM-12 y algunos pares con calles de un solo sentido no tienen camino; el origen igual queda en cache.
            }
        }

        // Cota de memoria de la cache: a lo mas un ResultadoDijkstra (O(V)) por origen, es decir O(V^2) en total.
        Assert.Equal(red.CantidadNodos, ruteo.OrigenesEnCache);
        Assert.Equal(red.CantidadNodos, ruteo.CalculosDijkstra);

        red.AgregarConexion(new ConexionVial("ALM-01", "DOM-07", 5.0, dobleSentido: false));
        ruteo.CalcularRuta("ALM-01", "DOM-07");
        Assert.Equal(1, ruteo.OrigenesEnCache); // al cambiar la red se vacia completa antes de responder
    }

    [Fact]
    public void Cache_SeInvalidaAlAgregarUnaConexion()
    {
        RedLogistica red = RedEjemplo.Crear();
        var ruteo = new ServicioRuteo(red);
        Assert.Equal(24.0, ruteo.CalcularRuta("ALM-01", "DOM-07").DistanciaTotalKm, 9);

        red.AgregarConexion(new ConexionVial("ALM-01", "DOM-07", 5.0, dobleSentido: false)); // atajo nuevo

        RutaEntrega nueva = ruteo.CalcularRuta("ALM-01", "DOM-07");
        Assert.Equal(5.0, nueva.DistanciaTotalKm, 9);
        Assert.Equal(new[] { "ALM-01", "DOM-07" }, Codigos(nueva.Camino));
        Assert.Equal(2, ruteo.CalculosDijkstra);
        Assert.Equal(1, ruteo.InvalidacionesCache);
    }

    [Fact]
    public void Cache_SeInvalidaAlEliminarUnaConexion()
    {
        RedLogistica red = RedEjemplo.Crear();
        var ruteo = new ServicioRuteo(red);
        ruteo.CalcularRuta("ALM-01", "DOM-07");

        red.EliminarConexion("DOM-05", "DOM-07", ambosSentidos: true); // se cierra la calle

        RutaEntrega desvio = ruteo.CalcularRuta("ALM-01", "DOM-07");
        Assert.Equal(new[] { "ALM-01", "ALM-02", "DOM-07" }, Codigos(desvio.Camino));
        Assert.Equal(39.0, desvio.DistanciaTotalKm, 9);
    }

    [Fact]
    public void Cache_ResultadoSinTrazaSeRecalculaSiAhoraSePideTraza()
    {
        var ruteo = new ServicioRuteo(RedEjemplo.Crear());
        ruteo.CalcularRuta("ALM-01", "DOM-07");

        ruteo.CalcularRuta("ALM-01", "DOM-07", conTraza: true);
        ruteo.CalcularRuta("ALM-01", "DOM-01"); // el resultado con traza sirve tambien sin traza

        Assert.Equal(2, ruteo.CalculosDijkstra);
        Assert.Equal(1, ruteo.AciertosCache);
    }

    // ---------------- PlanificarRecorrido (vecino mas cercano) ----------------

    [Fact]
    public void PlanificarRecorrido_TresParadas_OrdenDelVecinoMasCercanoYRegreso()
    {
        var ruteo = new ServicioRuteo(RedEjemplo.Crear());

        RecorridoVehiculo recorrido = ruteo.PlanificarRecorrido("ALM-01", new[] { "DOM-07", "DOM-01", "DOM-03" });

        // Desde ALM-01: DOM-01 a 10.5, DOM-03 a 14.8, DOM-07 a 24 -> DOM-01; desde DOM-01: DOM-03 a 10.8 -> DOM-03;
        // luego DOM-07 a 14.8 y regreso a ALM-01 a 24: total 10.5 + 10.8 + 14.8 + 24 = 60.1 km.
        Assert.Equal(new[] { "DOM-01", "DOM-03", "DOM-07" }, Codigos(recorrido.Paradas));
        Assert.Equal(60.1, recorrido.DistanciaTotalKm, 9);
        Assert.True(recorrido.RegresaABase);
        Assert.Empty(recorrido.Inalcanzables);
        AssertTramosContiguos(recorrido.Tramos, "ALM-01", "ALM-01", 60.1);
        _salida.WriteLine(recorrido.FormatearRecorrido());
    }

    [Fact]
    public void PlanificarRecorrido_ConDom12_LoReportaInalcanzableYSigueConElResto()
    {
        var ruteo = new ServicioRuteo(RedEjemplo.Crear());

        RecorridoVehiculo recorrido = ruteo.PlanificarRecorrido("ALM-02", new[] { "DOM-12", "DOM-08", "DOM-06" });

        Assert.Equal(new[] { "DOM-12" }, recorrido.Inalcanzables);
        Assert.Equal(2, recorrido.Paradas.Length);
        Assert.True(recorrido.RegresaABase);
        Assert.Contains("Inalcanzables: DOM-12", recorrido.FormatearRecorrido());
    }

    [Fact]
    public void PlanificarRecorrido_SinDestinos_SoloLaBaseYDistanciaCero()
    {
        var ruteo = new ServicioRuteo(RedEjemplo.Crear());

        RecorridoVehiculo recorrido = ruteo.PlanificarRecorrido("ALM-01", Array.Empty<string>());

        Assert.Empty(recorrido.Paradas);
        Assert.Empty(recorrido.Tramos);
        Assert.Equal(0, recorrido.DistanciaTotalKm);
        Assert.True(recorrido.RegresaABase);
    }

    [Fact]
    public void PlanificarRecorrido_DestinosRepetidosYLaBase_SeIgnoran()
    {
        var ruteo = new ServicioRuteo(RedEjemplo.Crear());

        RecorridoVehiculo recorrido = ruteo.PlanificarRecorrido("ALM-01", new[] { "DOM-01", "ALM-01", "DOM-01" });

        Assert.Equal(new[] { "DOM-01" }, Codigos(recorrido.Paradas));
        Assert.Equal(21.0, recorrido.DistanciaTotalKm, 9); // 10.5 de ida y 10.5 de regreso
    }

    [Fact]
    public void PlanificarRecorrido_ArgumentosInvalidos_Lanzan()
    {
        var ruteo = new ServicioRuteo(RedEjemplo.Crear());

        Assert.Throws<ArgumentNullException>(() => ruteo.PlanificarRecorrido("ALM-01", null!));
        Assert.Throws<ArgumentNullException>(() => ruteo.PlanificarRecorrido("ALM-01", new string[] { null! }));
        Assert.Throws<ClaveNoEncontradaException>(() => ruteo.PlanificarRecorrido("ALM-01", new[] { "DOM-99" }));
        Assert.Throws<ClaveNoEncontradaException>(() => ruteo.PlanificarRecorrido("BASE-X", new[] { "DOM-01" }));
    }

    [Fact]
    public void PlanificarRecorrido_CallesDeUnSentido_InalcanzableDesdeLaPosicionActualYSinRegreso()
    {
        // B -> A (1 km) y B -> C (5 km), ambas de un solo sentido; A no tiene salidas.
        var red = new RedLogistica(
            new[]
            {
                new NodoDistribucion("B", "Base", TipoNodo.AlmacenCentral, "25700"),
                new NodoDistribucion("A", "Parada A", TipoNodo.Domicilio, "25701"),
                new NodoDistribucion("C", "Parada C", TipoNodo.Domicilio, "25702"),
            },
            new[] { new ConexionVial("B", "A", 1, false), new ConexionVial("B", "C", 5, false) });
        var ruteo = new ServicioRuteo(red);

        RecorridoVehiculo recorrido = ruteo.PlanificarRecorrido("B", new[] { "C", "A" });

        Assert.Equal(new[] { "A" }, Codigos(recorrido.Paradas)); // A es el mas cercano
        Assert.Equal(new[] { "C" }, recorrido.Inalcanzables);    // desde A ya no se llega a C
        Assert.False(recorrido.RegresaABase);                     // ni de regreso a B
        Assert.Equal(1.0, recorrido.DistanciaTotalKm, 9);
        Assert.Contains("Aviso", recorrido.FormatearRecorrido());
    }
}
