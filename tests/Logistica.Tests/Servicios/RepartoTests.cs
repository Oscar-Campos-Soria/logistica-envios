using Logistica.Dominio.Entidades;
using Logistica.Dominio.Enumeraciones;
using Logistica.Dominio.Excepciones;
using Logistica.Estructuras.Excepciones;
using Logistica.Servicios.AsignacionCarga;
using Logistica.Servicios.Auditoria;
using Logistica.Servicios.Despacho;
using Logistica.Servicios.Reparto;
using Logistica.Servicios.Ruteo;
using Logistica.Tests.Dominio;

namespace Logistica.Tests.Servicios;

/// <summary>Escenario de reparto sobre la red de ejemplo: despacho, auditoria, ruteo, flota (VAN-150, CAM-300) y reparto.</summary>
internal sealed class EscenarioReparto
{
    public EscenarioReparto(int capacidadHistorial = 500)
    {
        Reloj = new RelojFijo(Fabrica.FechaBase);
        Despacho = new ServicioDespacho(new BufferRecepcionDinamico<Pedido>(), Reloj);
        Auditoria = new ServicioAuditoria(Reloj, capacidadHistorial);
        Ruteo = new ServicioRuteo(RedEjemplo.Crear());
        Van = new Vehiculo("VAN-150", 150, "ALM-01");
        Camion = new Vehiculo("CAM-300", 300, "ALM-01");
        Flota = new[] { Van, Camion };
        Asignacion = new ServicioAsignacionCarga(Despacho, Flota, Auditoria);
        Reparto = new ServicioReparto(Despacho, Ruteo, Auditoria, Flota);
    }

    public RelojFijo Reloj { get; }

    public ServicioDespacho Despacho { get; }

    public ServicioAuditoria Auditoria { get; }

    public ServicioRuteo Ruteo { get; }

    public Vehiculo Van { get; }

    public Vehiculo Camion { get; }

    public Vehiculo[] Flota { get; }

    public ServicioAsignacionCarga Asignacion { get; }

    public ServicioReparto Reparto { get; }

    /// <summary>Pedido de un paquete entregado en <paramref name="domicilio"/> (un nodo que existe en la red de ejemplo).</summary>
    public static Pedido Pedido(long folio, string domicilio, double kg = 10, Prioridad prioridad = Prioridad.Estandar)
    {
        var cliente = new Cliente((int)folio, $"Cliente {folio}", "25700", domicilio);
        var paquete = new Paquete($"GUIA-{folio:D6}", kg, "25700", prioridad, (int)folio);
        return new Pedido(folio, cliente, new[] { paquete }, Fabrica.FechaBase.AddMinutes(folio));
    }

    /// <summary>Recibe, procesa y asigna los pedidos (best-fit).</summary>
    public ResultadoAsignacion RecibirYAsignar(params Pedido[] pedidos)
    {
        foreach (Pedido pedido in pedidos)
        {
            Despacho.RecibirPedido(pedido);
        }

        Despacho.ProcesarRecepcion();
        return Asignacion.AsignarPendientes();
    }
}

public class ServicioRepartoTests
{
    [Fact]
    public void Constructor_ArgumentosInvalidos_Lanzan()
    {
        var e = new EscenarioReparto();

        Assert.Throws<ArgumentNullException>(() => new ServicioReparto(null!, e.Ruteo, e.Auditoria, e.Flota));
        Assert.Throws<ArgumentNullException>(() => new ServicioReparto(e.Despacho, null!, e.Auditoria, e.Flota));
        Assert.Throws<ArgumentNullException>(() => new ServicioReparto(e.Despacho, e.Ruteo, null!, e.Flota));
        Assert.Throws<ArgumentNullException>(() => new ServicioReparto(e.Despacho, e.Ruteo, e.Auditoria, (Vehiculo[])null!));
        Assert.Throws<ArgumentNullException>(() => new ServicioReparto(e.Despacho, e.Ruteo, e.Auditoria, (Logistica.Servicios.Flota.ServicioFlota)null!));
        Assert.Throws<ArgumentNullException>(() => new ServicioReparto(e.Despacho, e.Ruteo, e.Auditoria, new Vehiculo[] { null! }));
        Assert.Throws<ArgumentException>(() => new ServicioReparto(e.Despacho, e.Ruteo, e.Auditoria, new[] { e.Van, e.Van }));
    }

    [Fact]
    public void IniciarRuta_VehiculoConCarga_PedidosEnRutaYRecorridoGuardado()
    {
        var e = new EscenarioReparto();
        Pedido a = EscenarioReparto.Pedido(1, "DOM-01", kg: 100);
        Pedido b = EscenarioReparto.Pedido(2, "DOM-07", kg: 100);
        e.RecibirYAsignar(a, b); // VAN-150 no cabe con los dos: best-fit -> a en VAN, b en CAM

        RecorridoVehiculo recorrido = e.Reparto.IniciarRuta("CAM-300");

        Assert.Equal(EstadoVehiculo.EnRuta, e.Camion.Estado);
        Assert.Equal(EstadoPedido.EnRuta, b.Estado);
        Assert.Equal(EstadoPedido.AsignadoAVehiculo, a.Estado); // el otro vehiculo no sale
        Assert.Same(recorrido, e.Reparto.RecorridoActual("CAM-300"));
        Assert.Equal(new[] { "DOM-07" }, Array.ConvertAll(recorrido.Paradas, n => n.Codigo));
        Assert.True(recorrido.RegresaABase);
        Assert.Equal(new[] { b }, e.Reparto.PedidosEnRuta("CAM-300"));
        Assert.Empty(e.Reparto.PedidosEnRuta("VAN-150"));
        Assert.Equal(3, e.Auditoria.CantidadDeshacer); // dos asignaciones + iniciar ruta
    }

    [Fact]
    public void IniciarRuta_SinCarga_LanzaReglaDeNegocioYNoCambiaNada()
    {
        var e = new EscenarioReparto();

        Assert.Throws<ReglaDeNegocioException>(() => e.Reparto.IniciarRuta("VAN-150"));

        Assert.Equal(EstadoVehiculo.EnBase, e.Van.Estado);
        Assert.Equal(0, e.Auditoria.CantidadDeshacer);
        Assert.Throws<ReglaDeNegocioException>(() => e.Reparto.RecorridoActual("VAN-150"));
    }

    [Fact]
    public void IniciarRuta_YaEnRuta_LanzaReglaDeNegocio()
    {
        var e = new EscenarioReparto();
        e.RecibirYAsignar(EscenarioReparto.Pedido(1, "DOM-01"));
        e.Reparto.IniciarRuta("VAN-150");

        Assert.Throws<ReglaDeNegocioException>(() => e.Reparto.IniciarRuta("VAN-150"));
        Assert.Equal(2, e.Auditoria.CantidadDeshacer);
    }

    [Fact]
    public void Operaciones_PlacaInexistente_LanzanClaveNoEncontrada()
    {
        var e = new EscenarioReparto();

        Assert.Throws<ClaveNoEncontradaException>(() => e.Reparto.IniciarRuta("XXX-000"));
        Assert.Throws<ClaveNoEncontradaException>(() => e.Reparto.FinalizarRuta("XXX-000"));
        Assert.Throws<ClaveNoEncontradaException>(() => e.Reparto.RecorridoActual("XXX-000"));
        Assert.Throws<ClaveNoEncontradaException>(() => e.Reparto.PedidosEnRuta("XXX-000"));
    }

    [Fact]
    public void DeshacerIniciarRuta_DejaVehiculoPedidosYRecorridoComoEstaban()
    {
        var e = new EscenarioReparto();
        Pedido pedido = EscenarioReparto.Pedido(1, "DOM-03");
        e.RecibirYAsignar(pedido);
        e.Reparto.IniciarRuta("VAN-150");

        IOperacionRevertible deshecha = e.Auditoria.Deshacer();

        Assert.IsType<OperacionIniciarRuta>(deshecha);
        Assert.Equal(EstadoVehiculo.EnBase, e.Van.Estado);
        Assert.Equal(EstadoPedido.AsignadoAVehiculo, pedido.Estado);
        Assert.True(e.Van.Contiene(1));
        Assert.Throws<ReglaDeNegocioException>(() => e.Reparto.RecorridoActual("VAN-150"));

        e.Auditoria.Rehacer();
        Assert.Equal(EstadoVehiculo.EnRuta, e.Van.Estado);
        Assert.Equal(EstadoPedido.EnRuta, pedido.Estado);
    }

    [Fact]
    public void ConfirmarEntrega_PedidoEnRuta_EntregaDescargaYSePuedeDeshacerYRehacer()
    {
        var e = new EscenarioReparto();
        Pedido pedido = EscenarioReparto.Pedido(1, "DOM-03", kg: 30);
        e.RecibirYAsignar(pedido);
        e.Reparto.IniciarRuta("VAN-150");

        Assert.Same(pedido, e.Reparto.ConfirmarEntrega(1));
        Assert.Equal(EstadoPedido.Entregado, pedido.Estado);
        Assert.False(e.Van.Contiene(1));
        Assert.Equal(0, e.Van.CargaActualKg);
        Assert.Equal(1, e.Reparto.CantidadEntregados);

        e.Auditoria.Deshacer();
        Assert.Equal(EstadoPedido.EnRuta, pedido.Estado);
        Assert.True(e.Van.Contiene(1));
        Assert.Equal(30, e.Van.CargaActualKg, 9);
        Assert.Equal(0, e.Reparto.CantidadEntregados);

        e.Auditoria.Rehacer();
        Assert.Equal(EstadoPedido.Entregado, pedido.Estado);
        Assert.Equal(1, e.Reparto.CantidadEntregados);
    }

    [Fact]
    public void ConfirmarEntrega_PedidoQueNoEstaEnRuta_LanzaReglaDeNegocioYNoCambiaNada()
    {
        var e = new EscenarioReparto();
        Pedido pedido = EscenarioReparto.Pedido(1, "DOM-03");
        e.RecibirYAsignar(pedido); // cargado, pero el vehiculo sigue en base

        Assert.Throws<ReglaDeNegocioException>(() => e.Reparto.ConfirmarEntrega(1));
        Assert.Equal(EstadoPedido.AsignadoAVehiculo, pedido.Estado);
        Assert.True(e.Van.Contiene(1));
        Assert.Equal(0, e.Reparto.CantidadEntregados);
    }

    [Fact]
    public void ConfirmarEntrega_FolioQueNoEstaEnNingunVehiculo_LanzaClaveNoEncontrada()
    {
        var e = new EscenarioReparto();

        Assert.Throws<ClaveNoEncontradaException>(() => e.Reparto.ConfirmarEntrega(99));
        Assert.Throws<ClaveNoEncontradaException>(() => e.Reparto.RegistrarEntregaFallida(99, "sin acceso"));
    }

    [Fact]
    public void RegistrarEntregaFallida_PedidoEnRuta_RegresaAlFrenteDePendientesDeCargaYSeDeshace()
    {
        var e = new EscenarioReparto();
        Pedido enRuta = EscenarioReparto.Pedido(1, "DOM-03", kg: 20);
        e.RecibirYAsignar(enRuta);
        e.Reparto.IniciarRuta("VAN-150");
        Pedido esperando = EscenarioReparto.Pedido(2, "DOM-05", kg: 20);
        e.Despacho.RecibirPedido(esperando);
        e.Despacho.ProcesarRecepcion();
        e.Despacho.DespacharSiguiente(); // queda Despachado, pendiente de carga

        Assert.Same(enRuta, e.Reparto.RegistrarEntregaFallida(1, "Domicilio cerrado"));

        Assert.Equal(EstadoPedido.Despachado, enRuta.Estado);
        Assert.False(e.Van.Contiene(1));
        Assert.Equal(new[] { enRuta, esperando }, e.Despacho.PendientesDeCarga()); // al FRENTE
        Assert.Equal(1, e.Reparto.CantidadEntregasFallidas);
        Assert.Contains("Domicilio cerrado", e.Auditoria.OperacionesParaDeshacer()[0]);

        e.Auditoria.Deshacer();
        Assert.Equal(EstadoPedido.EnRuta, enRuta.Estado);
        Assert.True(e.Van.Contiene(1));
        Assert.Equal(new[] { esperando }, e.Despacho.PendientesDeCarga());
        Assert.Equal(0, e.Reparto.CantidadEntregasFallidas);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void RegistrarEntregaFallida_SinMotivo_LanzaArgumentException(string motivo)
    {
        var e = new EscenarioReparto();

        Assert.Throws<ArgumentException>(() => e.Reparto.RegistrarEntregaFallida(1, motivo));
        Assert.Throws<ArgumentNullException>(() => e.Reparto.RegistrarEntregaFallida(1, null!));
    }

    [Fact]
    public void FinalizarRuta_ConPedidosPendientes_LanzaReglaDeNegocio()
    {
        var e = new EscenarioReparto();
        e.RecibirYAsignar(EscenarioReparto.Pedido(1, "DOM-03"));

        Assert.Throws<ReglaDeNegocioException>(() => e.Reparto.FinalizarRuta("VAN-150")); // en base
        e.Reparto.IniciarRuta("VAN-150");
        Assert.Throws<ReglaDeNegocioException>(() => e.Reparto.FinalizarRuta("VAN-150")); // aun lleva 1 pedido
        Assert.Equal(EstadoVehiculo.EnRuta, e.Van.Estado);
    }

    [Fact]
    public void FinalizarRuta_SinPedidos_RegresaABaseYDeshacerLoDevuelveARuta()
    {
        var e = new EscenarioReparto();
        e.RecibirYAsignar(EscenarioReparto.Pedido(1, "DOM-03"));
        RecorridoVehiculo recorrido = e.Reparto.IniciarRuta("VAN-150");
        e.Reparto.ConfirmarEntrega(1);

        e.Reparto.FinalizarRuta("VAN-150");

        Assert.Equal(EstadoVehiculo.EnBase, e.Van.Estado);
        Assert.Throws<ReglaDeNegocioException>(() => e.Reparto.RecorridoActual("VAN-150"));

        e.Auditoria.Deshacer();
        Assert.Equal(EstadoVehiculo.EnRuta, e.Van.Estado);
        Assert.Same(recorrido, e.Reparto.RecorridoActual("VAN-150"));
    }

    [Fact]
    public void Operaciones_HistorialLleno_NoSeEjecutan()
    {
        var e = new EscenarioReparto(capacidadHistorial: 1);
        Pedido pedido = EscenarioReparto.Pedido(1, "DOM-03");
        e.RecibirYAsignar(pedido); // ocupa la unica casilla del historial

        Assert.Throws<DesbordamientoException>(() => e.Reparto.IniciarRuta("VAN-150"));
        Assert.Equal(EstadoVehiculo.EnBase, e.Van.Estado);
        Assert.Equal(EstadoPedido.AsignadoAVehiculo, pedido.Estado);
    }

    /// <summary>
    /// Ciclo de vida completo con la auditoria: cada paso verifica el estado, y despues se deshace todo. La auditoria
    /// llega hasta EnColaDespacho: recibir y procesar la recepcion (Registrado -&gt; EnColaDespacho) no son operaciones
    /// revertibles, son la entrada del sistema; el primer paso que registra la auditoria es el despacho.
    /// </summary>
    [Fact]
    public void CicloCompleto_DeRegistradoAEntregadoYDeshacerHastaDondeLlegaLaAuditoria()
    {
        var e = new EscenarioReparto();
        Pedido pedido = EscenarioReparto.Pedido(1, "DOM-07", kg: 40);

        e.Despacho.RecibirPedido(pedido);
        Assert.Equal(EstadoPedido.Registrado, pedido.Estado);
        e.Despacho.ProcesarRecepcion();
        Assert.Equal(EstadoPedido.EnColaDespacho, pedido.Estado);
        e.Auditoria.Ejecutar(new OperacionDespachar(e.Despacho));
        Assert.Equal(EstadoPedido.Despachado, pedido.Estado);
        Assert.Single(e.Asignacion.AsignarPendientes().Asignaciones);
        Assert.Equal(EstadoPedido.AsignadoAVehiculo, pedido.Estado);
        e.Reparto.IniciarRuta("VAN-150");
        Assert.Equal(EstadoPedido.EnRuta, pedido.Estado);
        e.Reparto.ConfirmarEntrega(1);
        Assert.Equal(EstadoPedido.Entregado, pedido.Estado);
        Assert.Equal(4, e.Auditoria.CantidadDeshacer);

        EstadoPedido[] esperados = { EstadoPedido.EnRuta, EstadoPedido.AsignadoAVehiculo, EstadoPedido.Despachado, EstadoPedido.EnColaDespacho };
        foreach (EstadoPedido esperado in esperados)
        {
            e.Auditoria.Deshacer();
            Assert.Equal(esperado, pedido.Estado);
        }

        Assert.False(e.Auditoria.PuedeDeshacer); // hasta aqui llega: Registrado -> EnColaDespacho no se audita
        Assert.Same(pedido, e.Despacho.VerSiguiente());
        Assert.Equal(EstadoVehiculo.EnBase, e.Van.Estado);
        Assert.Equal(0, e.Van.CantidadPedidos);
        Assert.Equal(0, e.Reparto.CantidadEntregados);
        Assert.Empty(e.Despacho.PendientesDeCarga());
    }

    [Fact]
    public void EntregaFallida_SeReasignaAOtroVehiculoEnLaSiguienteAsignacion()
    {
        var e = new EscenarioReparto();
        Pedido pedido = EscenarioReparto.Pedido(1, "DOM-03", kg: 60);
        e.RecibirYAsignar(pedido);
        Assert.True(e.Van.Contiene(1)); // best-fit: la VAN-150 es la mas ajustada
        e.Reparto.IniciarRuta("VAN-150");
        e.Reparto.RegistrarEntregaFallida(1, "Nadie recibio");

        ResultadoAsignacion resultado = e.Asignacion.AsignarPendientes();

        AsignacionPedido asignacion = Assert.Single(resultado.Asignaciones);
        Assert.Equal("CAM-300", asignacion.Placa); // la VAN-150 sigue en ruta: se ignora
        Assert.Equal(OrigenAsignacion.PendientesDeCarga, asignacion.Origen);
        Assert.Equal(EstadoPedido.AsignadoAVehiculo, pedido.Estado);
        Assert.True(e.Camion.Contiene(1));
        Assert.False(e.Van.Contiene(1));
        Assert.Empty(e.Despacho.PendientesDeCarga());
    }

    [Fact]
    public void DeshacerEntregaFallida_PedidoCanceladoMientrasEsperaba_LanzaYNoCambiaNada()
    {
        var e = new EscenarioReparto();
        Pedido pedido = EscenarioReparto.Pedido(1, "DOM-03");
        e.RecibirYAsignar(pedido);
        e.Reparto.IniciarRuta("VAN-150");
        e.Reparto.RegistrarEntregaFallida(1, "Nadie recibio");
        e.Despacho.Cancelar(1, out _); // fuera de la auditoria

        Assert.Throws<ReglaDeNegocioException>(() => e.Auditoria.Deshacer());

        Assert.Equal(EstadoPedido.Cancelado, pedido.Estado);
        Assert.False(e.Van.Contiene(1));
        Assert.Equal(1, e.Reparto.CantidadEntregasFallidas);
        Assert.True(e.Auditoria.PuedeDeshacer); // la operacion sigue en la cima
    }

    [Fact]
    public void DeshacerIniciarRuta_CargaModificadaFueraDeLaAuditoria_LanzaYNoCambiaNada()
    {
        var e = new EscenarioReparto();
        e.RecibirYAsignar(EscenarioReparto.Pedido(1, "DOM-03"), EscenarioReparto.Pedido(2, "DOM-05"));
        e.Reparto.IniciarRuta("VAN-150");
        e.Van.Descargar(2); // la carga ya no es la que salio a ruta

        Assert.Throws<ReglaDeNegocioException>(() => e.Auditoria.Deshacer());

        Assert.Equal(EstadoVehiculo.EnRuta, e.Van.Estado);
        Assert.NotNull(e.Reparto.RecorridoActual("VAN-150"));
    }

    [Fact]
    public void DeshacerFinalizarRuta_VehiculoConCargaNueva_LanzaYSigueEnBase()
    {
        var e = new EscenarioReparto();
        e.RecibirYAsignar(EscenarioReparto.Pedido(1, "DOM-03"));
        e.Reparto.IniciarRuta("VAN-150");
        e.Reparto.ConfirmarEntrega(1);
        e.Reparto.FinalizarRuta("VAN-150");
        Pedido nuevo = EscenarioReparto.Pedido(2, "DOM-05");
        nuevo.CambiarEstadoPorReversion(EstadoPedido.AsignadoAVehiculo);
        e.Van.Cargar(nuevo); // fuera de la auditoria

        Assert.Throws<ReglaDeNegocioException>(() => e.Auditoria.Deshacer());
        Assert.Equal(EstadoVehiculo.EnBase, e.Van.Estado);
    }

    [Fact]
    public void Revertir_OperacionesNuncaEjecutadas_LanzanReglaDeNegocio()
    {
        var e = new EscenarioReparto();

        Assert.Throws<ReglaDeNegocioException>(() => new OperacionConfirmarEntrega(e.Reparto, 1).Revertir());
        Assert.Throws<ReglaDeNegocioException>(() => new OperacionEntregaFallida(e.Reparto, 1, "x").Revertir());
        Assert.Equal("Confirmar entrega del pedido 1", new OperacionConfirmarEntrega(e.Reparto, 1).Descripcion);
        Assert.Equal("Entrega fallida del pedido 1: x", new OperacionEntregaFallida(e.Reparto, 1, "x").Descripcion);
    }
}
