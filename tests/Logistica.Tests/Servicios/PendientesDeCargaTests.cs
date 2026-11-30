using Logistica.Dominio.Entidades;
using Logistica.Dominio.Enumeraciones;
using Logistica.Servicios.AsignacionCarga;
using Logistica.Servicios.Auditoria;
using Logistica.Servicios.Despacho;
using Logistica.Tests.Dominio;

namespace Logistica.Tests.Servicios;

/// <summary>
/// Defecto del checkpoint 7: los pedidos despachados a mano (DespacharSiguiente) quedaban Despachados sin vehiculo y
/// AsignarPendientes solo consumia la cola de prioridad, asi que nunca se cargaban.
/// </summary>
public class PendientesDeCargaTests
{
    private readonly RelojFijo _reloj = new(Fabrica.FechaBase.AddDays(1));

    private (ServicioDespacho Despacho, ServicioAuditoria Auditoria) Crear(params Pedido[] pedidos)
    {
        var despacho = new ServicioDespacho(new BufferRecepcionDinamico<Pedido>(), _reloj);
        foreach (Pedido p in pedidos)
        {
            despacho.RecibirPedido(p);
        }

        despacho.ProcesarRecepcion();
        return (despacho, new ServicioAuditoria(_reloj));
    }

    [Fact]
    public void AsignarPendientes_DespachadosAMano_SeAsignanPrimero()
    {
        Pedido urgente1 = Fabrica.Pedido(1, Prioridad.Express, 10);
        Pedido urgente2 = Fabrica.Pedido(2, Prioridad.Express, 10);
        Pedido normal = Fabrica.Pedido(3, Prioridad.Estandar, 10);
        (ServicioDespacho despacho, ServicioAuditoria auditoria) = Crear(urgente1, urgente2, normal);
        auditoria.Ejecutar(new OperacionDespachar(despacho));
        auditoria.Ejecutar(new OperacionDespachar(despacho));

        ResultadoAsignacion resultado = new ServicioAsignacionCarga(despacho, new[] { new Vehiculo("A", 100, "ALM-01") }, auditoria).AsignarPendientes();

        Assert.Equal(new long[] { 1, 2, 3 }, resultado.Asignaciones.Select(a => a.Folio).ToArray());
        Assert.Equal(EstadoPedido.AsignadoAVehiculo, urgente1.Estado);
        Assert.Equal(EstadoPedido.AsignadoAVehiculo, urgente2.Estado);
        Assert.Equal(EstadoPedido.AsignadoAVehiculo, normal.Estado);
    }

    [Fact]
    public void Despachar_DejaElPedidoEnPendientesDeCarga_YDeshacerLoRetira()
    {
        (ServicioDespacho despacho, ServicioAuditoria auditoria) = Crear(Fabrica.Pedido(1), Fabrica.Pedido(2));
        auditoria.Ejecutar(new OperacionDespachar(despacho));
        Assert.Equal(1, despacho.CantidadPendientesDeCarga);
        Assert.Equal(1, despacho.PendientesDeCarga()[0].Folio);

        auditoria.Deshacer();

        Assert.Equal(0, despacho.CantidadPendientesDeCarga);
        Assert.Equal(2, despacho.PendientesEnCola);
        Assert.Equal(1, despacho.VerSiguiente().Folio);
    }

    [Fact]
    public void DeshacerAsignacionDeUnDespachado_VuelveAlFrenteDePendientes_YLuegoSePuedeDeshacerElDespacho()
    {
        Pedido pedido = Fabrica.Pedido(1, Prioridad.Express, 10);
        (ServicioDespacho despacho, ServicioAuditoria auditoria) = Crear(pedido, Fabrica.Pedido(2));
        var vehiculo = new Vehiculo("A", 100, "ALM-01");
        auditoria.Ejecutar(new OperacionDespachar(despacho));
        new ServicioAsignacionCarga(despacho, new[] { vehiculo }, auditoria).AsignarPendientes();
        Assert.Equal(2, vehiculo.CantidadPedidos);

        // Mientras siga asignado, deshacer su despacho no es posible: se respeta el orden LIFO.
        auditoria.Deshacer(); // asignacion del folio 2 (de la cola)
        auditoria.Deshacer(); // asignacion del folio 1 (de pendientes de carga)
        Assert.Equal(EstadoPedido.Despachado, pedido.Estado);
        Assert.Same(pedido, despacho.PendientesDeCarga()[0]);
        Assert.False(vehiculo.Contiene(1));

        auditoria.Deshacer(); // el despacho
        Assert.Equal(EstadoPedido.EnColaDespacho, pedido.Estado);
        Assert.Same(pedido, despacho.VerSiguiente());
        Assert.Equal(0, despacho.CantidadPendientesDeCarga);
    }

    [Fact]
    public void NoAdelantar_UnDespachadoQueNoCabeAhora_DetieneAntesDeLaCola()
    {
        Pedido pesado = Fabrica.Pedido(1, Prioridad.Express, 40);
        Pedido ligero = Fabrica.Pedido(2, Prioridad.Estandar, 5);
        (ServicioDespacho despacho, ServicioAuditoria auditoria) = Crear(pesado, ligero);
        auditoria.Ejecutar(new OperacionDespachar(despacho));
        var vehiculo = new Vehiculo("A", 50, "ALM-01");
        vehiculo.Cargar(Fabrica.Pedido(900, pesoKg: 30));

        ResultadoAsignacion resultado = new ServicioAsignacionCarga(despacho, new[] { vehiculo }, auditoria).AsignarPendientes();

        Assert.Empty(resultado.Asignaciones);
        Assert.Equal(MotivoDetencion.NoCabeEnNingunVehiculo, resultado.Motivo);
        Assert.Equal(1, resultado.FolioDetenido);
        Assert.Equal(EstadoPedido.EnColaDespacho, ligero.Estado);
    }

    [Fact]
    public void DespachadoMasPesadoQueLaFlota_SeRechazaYDeshacerLoDevuelveAPendientes()
    {
        Pedido gigante = Fabrica.Pedido(1, Prioridad.Express, 500);
        (ServicioDespacho despacho, ServicioAuditoria auditoria) = Crear(gigante, Fabrica.Pedido(2, pesoKg: 5));
        auditoria.Ejecutar(new OperacionDespachar(despacho));

        ResultadoAsignacion resultado = new ServicioAsignacionCarga(despacho, new[] { new Vehiculo("A", 100, "ALM-01") }, auditoria).AsignarPendientes();

        Assert.Equal(1, Assert.Single(resultado.Rechazados).Folio);
        Assert.Equal(EstadoPedido.Cancelado, gigante.Estado);
        Assert.Equal(new long[] { 2 }, resultado.Asignaciones.Select(a => a.Folio).ToArray());

        auditoria.Deshacer(); // asignacion del 2
        auditoria.Deshacer(); // rechazo (cancelacion) del 1
        Assert.Equal(EstadoPedido.Despachado, gigante.Estado);
        Assert.Same(gigante, despacho.PendientesDeCarga()[0]);
    }

    [Fact]
    public void Cancelar_UnDespachadoPendienteDeCarga_LoRetiraYDeshacerLoRestaura()
    {
        (ServicioDespacho despacho, ServicioAuditoria auditoria) = Crear(Fabrica.Pedido(1));
        auditoria.Ejecutar(new OperacionDespachar(despacho));
        Pedido pedido = despacho.PendientesDeCarga()[0];

        auditoria.Ejecutar(new OperacionCancelarPedido(despacho, 1));
        Assert.Equal(EstadoPedido.Cancelado, pedido.Estado);
        Assert.Equal(0, despacho.CantidadPendientesDeCarga);

        auditoria.Deshacer();
        Assert.Equal(EstadoPedido.Despachado, pedido.Estado);
        Assert.Equal(1, despacho.CantidadPendientesDeCarga);
    }
}
