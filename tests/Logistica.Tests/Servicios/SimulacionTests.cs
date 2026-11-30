using Logistica.Dominio.Entidades;
using Logistica.Dominio.Enumeraciones;
using Logistica.Estructuras.Excepciones;
using Logistica.Servicios.Auditoria;
using Logistica.Servicios.Catalogo;
using Logistica.Servicios.Clientes;
using Logistica.Servicios.Despacho;
using Logistica.Servicios.Ruteo;
using Logistica.Servicios.Simulacion;
using Logistica.Tests.Dominio;

namespace Logistica.Tests.Servicios;

public class GeneradorDatosTests
{
    private static GeneradorDatos Crear(int semilla = 42) => new(semilla, new RelojFijo(Fabrica.FechaBase));

    [Fact]
    public void MismaSemilla_MismosDatos_YOtraSemillaDatosDistintos()
    {
        static string Huella(GeneradorDatos g)
        {
            Pedido[] pedidos = g.GenerarPedidos(50, g.GenerarClientes(5));
            return string.Join("|", pedidos.Select(p => $"{p.Folio}:{p.Cliente.Id}:{p.PesoTotalKg}:{p.Prioridad}:{p.CantidadPaquetes}"));
        }

        Assert.Equal(Huella(Crear(1)), Huella(Crear(1)));
        Assert.NotEqual(Huella(Crear(1)), Huella(Crear(2)));
    }

    [Fact]
    public void GenerarClientes_LigadosEnOrdenADom01HastaDom11ConSuCodigoPostal()
    {
        RedLogistica red = RedEjemplo.Crear();

        Cliente[] clientes = Crear().GenerarClientes(13);

        Assert.Equal(Enumerable.Range(1, 13).ToArray(), clientes.Select(c => c.Id).ToArray());
        Assert.Equal("DOM-01", clientes[0].NodoDomicilio);
        Assert.Equal("DOM-11", clientes[10].NodoDomicilio);
        Assert.Equal("DOM-01", clientes[11].NodoDomicilio); // vuelve a empezar: nunca DOM-12
        Assert.All(clientes, c => Assert.Equal(red.ObtenerNodo(c.NodoDomicilio).CodigoPostal, c.CodigoPostal));
    }

    [Fact]
    public void GenerarPedidos_RangosGuiasConsecutivasYFechasCrecientes()
    {
        GeneradorDatos generador = Crear();
        Pedido[] pedidos = generador.GenerarPedidos(200, generador.GenerarClientes(10));

        long guia = 1;
        for (int i = 0; i < pedidos.Length; i++)
        {
            Pedido p = pedidos[i];
            Assert.Equal(i + 1, p.Folio);
            Assert.InRange(p.CantidadPaquetes, 1, 3);
            if (i > 0)
            {
                Assert.True(p.FechaRegistro > pedidos[i - 1].FechaRegistro); // el reloj fijo no avanza: se suma 1 s
            }

            foreach (Paquete paquete in p.ObtenerPaquetes())
            {
                Assert.Equal($"GUIA-{guia++:D6}", paquete.NumeroGuia);
                Assert.InRange(paquete.PesoKg, GeneradorDatos.PesoMinimoKg, GeneradorDatos.PesoMaximoKg);
                Assert.Equal(p.Cliente.CodigoPostal, paquete.CodigoPostal);
            }
        }
    }

    [Fact]
    public void GenerarLote_AproximadamenteTreintaPorCientoExpress()
    {
        Paquete[] lote = Crear().GenerarLote(10_000);

        double proporcion = lote.Count(p => p.Prioridad == Prioridad.Express) / 10_000.0;

        Assert.InRange(proporcion, 0.28, 0.32);
        Assert.Equal(10_000, lote.Select(p => p.NumeroGuia).Distinct().Count());
    }

    [Fact]
    public void CrearPedido_ManualContinuaLosConsecutivos()
    {
        GeneradorDatos generador = Crear();
        Cliente cliente = generador.GenerarClientes(1)[0];
        generador.GenerarPedido(cliente); // consume folio 1 y al menos una guia

        Pedido manual = generador.CrearPedido(cliente, new[] { 10.0, 2.5 }, new[] { Prioridad.Estandar, Prioridad.Express });

        Assert.Equal(2, manual.Folio);
        Assert.Equal(Prioridad.Express, manual.Prioridad);
        Assert.Equal(12.5, manual.PesoTotalKg);
        Assert.Throws<ArgumentException>(() => generador.CrearPedido(cliente, new[] { 1.0 }, Array.Empty<Prioridad>()));
    }

    [Fact]
    public void GenerarPedidos_SinClientes_LanzaArgumentException()
    {
        Assert.Throws<ArgumentException>(() => Crear().GenerarPedidos(1, Array.Empty<Cliente>()));
        Assert.Empty(Crear().GenerarPedidos(0, Array.Empty<Cliente>()));
    }
}

public class ServiciosDeAplicacionTests
{
    private readonly RelojFijo _reloj = new(Fabrica.FechaBase);

    [Fact]
    public void RegistroPedidos_RegistraGuiasYRecibeEnElBuffer()
    {
        var catalogo = new ServicioCatalogo();
        var despacho = new ServicioDespacho(new BufferRecepcionDinamico<Pedido>(), _reloj);
        var registro = new ServicioRegistroPedidos(despacho, catalogo);
        var pedido = new Pedido(1, Fabrica.Cliente(), new[] { Fabrica.Paquete(1), Fabrica.Paquete(2) }, Fabrica.FechaBase);

        registro.Registrar(pedido);

        Assert.Equal(2, catalogo.Contar);
        Assert.Equal(1, despacho.PendientesEnBuffer);
        Assert.Equal(1, registro.PedidosRegistrados);
    }

    [Fact]
    public void RegistroPedidos_GuiaDuplicada_NoModificaNada()
    {
        var catalogo = new ServicioCatalogo();
        catalogo.Registrar(Fabrica.Paquete(2));
        var despacho = new ServicioDespacho(new BufferRecepcionDinamico<Pedido>(), _reloj);
        var registro = new ServicioRegistroPedidos(despacho, catalogo);

        Assert.Throws<ClaveDuplicadaException>(() =>
            registro.Registrar(new Pedido(1, Fabrica.Cliente(), new[] { Fabrica.Paquete(1), Fabrica.Paquete(2) }, Fabrica.FechaBase)));

        Assert.Equal(1, catalogo.Contar);
        Assert.Equal(0, despacho.PendientesEnBuffer);
    }

    [Fact]
    public void RegistroPedidos_BufferLleno_RetiraLasGuiasDelCatalogo()
    {
        var catalogo = new ServicioCatalogo();
        var despacho = new ServicioDespacho(new BufferRecepcionEstatico<Pedido>(1), _reloj);
        var registro = new ServicioRegistroPedidos(despacho, catalogo);
        registro.Registrar(Fabrica.Pedido(1));

        Assert.Throws<DesbordamientoException>(() => registro.Registrar(Fabrica.Pedido(2)));

        Assert.Equal(1, catalogo.Contar);
        Assert.False(catalogo.IntentarBuscar("GUIA-000002", out _));
        Assert.Equal(1, registro.PedidosRegistrados);
    }

    [Fact]
    public void ServicioClientes_RegistrarObtenerYTodos()
    {
        var clientes = new ServicioClientes();
        clientes.Registrar(Fabrica.Cliente(2));
        clientes.Registrar(Fabrica.Cliente(1));

        Assert.Equal(2, clientes.Obtener(2).Id);
        Assert.Equal(new[] { 2, 1 }, clientes.Todos().Select(c => c.Id).ToArray());
        Assert.Throws<ClaveNoEncontradaException>(() => clientes.Obtener(9));
        Assert.Throws<ClaveDuplicadaException>(() => clientes.Registrar(Fabrica.Cliente(1)));
        Assert.False(clientes.IntentarObtener(9, out _));
    }

    [Fact]
    public void Auditoria_OperacionesParaDeshacerYRehacer_DeLaCimaAlFondo()
    {
        var despacho = new ServicioDespacho(new BufferRecepcionDinamico<Pedido>(), _reloj);
        foreach (long folio in new long[] { 1, 2, 3 })
        {
            despacho.RecibirPedido(Fabrica.Pedido(folio));
        }

        despacho.ProcesarRecepcion();
        var auditoria = new ServicioAuditoria(_reloj);
        for (int i = 0; i < 3; i++)
        {
            auditoria.Ejecutar(new OperacionDespachar(despacho));
        }

        auditoria.Deshacer();

        Assert.Equal(new[] { "Despachar pedido 2 (Estandar)", "Despachar pedido 1 (Estandar)" }, auditoria.OperacionesParaDeshacer());
        Assert.Equal(new[] { "Despachar pedido 3 (Estandar)" }, auditoria.OperacionesParaRehacer());
    }

    [Fact]
    public void Catalogo_ObtenerMetricas_ReflejaLosIndices()
    {
        var catalogo = new ServicioCatalogo();
        for (int i = 1; i <= 100; i++)
        {
            catalogo.Registrar(Fabrica.Paquete(i));
        }

        MetricasCatalogo m = catalogo.ObtenerMetricas();

        Assert.Equal(100, m.Paquetes);
        Assert.Equal(256, m.Cubetas); // 100 > 0.75 * 128 = 96, asi que llega a 256
        Assert.Equal(4, m.TotalRehashes); // 16 -> 32 -> 64 -> 128 -> 256
        Assert.InRange(m.AlturaAvl, 7, 9);
        Assert.Equal(100 / 256.0, m.FactorCarga);
    }

    [Fact]
    public void Ruteo_PlanificarRecorridoDeUnVehiculo_UsaLosDomiciliosDeSuCarga()
    {
        var ruteo = new ServicioRuteo(RedEjemplo.Crear());
        var vehiculo = new Vehiculo("VAN-1", 100, "ALM-01");
        vehiculo.Cargar(new Pedido(1, new Cliente(1, "A", "25700", "DOM-03"), new[] { Fabrica.Paquete(1) }, Fabrica.FechaBase));
        vehiculo.Cargar(new Pedido(2, new Cliente(1, "A", "25700", "DOM-01"), new[] { Fabrica.Paquete(2) }, Fabrica.FechaBase));

        RecorridoVehiculo recorrido = ruteo.PlanificarRecorrido(vehiculo);

        Assert.Equal(new[] { "DOM-01", "DOM-03" }, recorrido.Paradas.Select(n => n.Codigo).ToArray());
        Assert.Throws<ArgumentNullException>(() => ruteo.PlanificarRecorrido((Vehiculo)null!));
    }
}
