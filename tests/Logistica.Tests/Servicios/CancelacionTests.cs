using Logistica.Dominio.Entidades;
using Logistica.Dominio.Enumeraciones;
using Logistica.Servicios.Auditoria;
using Logistica.Servicios.Despacho;
using Logistica.Tests.Dominio;

namespace Logistica.Tests.Servicios;

public class CancelacionTests
{
    private readonly RelojFijo _reloj = new(Fabrica.FechaBase.AddDays(1));

    /// <summary>
    /// REPRODUCCION del defecto pendiente del 6a: se cancela un pedido de la cola, el despacho lo DESCARTA del
    /// monticulo (eliminacion perezosa) y despues se deshace la cancelacion. El pedido debe volver a estar en la cola
    /// de verdad, no solo marcado EnColaDespacho.
    /// </summary>
    [Fact]
    public void DeshacerCancelacion_PedidoYaDescartadoDelMonticulo_VuelveALaColaDeVerdad()
    {
        var despacho = new ServicioDespacho(new BufferRecepcionDinamico<Pedido>(), _reloj);
        var auditoria = new ServicioAuditoria(_reloj);
        Pedido urgente = Fabrica.Pedido(1, Prioridad.Express);
        Pedido normal = Fabrica.Pedido(2);
        despacho.RecibirPedido(urgente);
        despacho.RecibirPedido(normal);
        despacho.ProcesarRecepcion();

        auditoria.Ejecutar(new OperacionCancelarPedido(despacho, 1));
        Assert.Same(normal, despacho.VerSiguiente()); // aqui el despacho DESCARTA al urgente cancelado
        Assert.Equal(1, despacho.PedidosDescartados);

        auditoria.Deshacer();

        Assert.Equal(EstadoPedido.EnColaDespacho, urgente.Estado);
        Assert.Same(urgente, despacho.VerSiguiente()); // debe volver al frente (es Express)
        Assert.Equal(2, despacho.PendientesEnCola);
        Assert.Same(urgente, despacho.DespacharSiguiente());
        Assert.Same(normal, despacho.DespacharSiguiente());
    }

    private (ServicioDespacho Despacho, ServicioAuditoria Auditoria) Crear(IBufferRecepcion<Pedido>? buffer = null) =>
        (new ServicioDespacho(buffer ?? new BufferRecepcionDinamico<Pedido>(), _reloj), new ServicioAuditoria(_reloj));

    [Fact]
    public void DeshacerCancelacion_AntesDeQueSeDescarte_ConservaSuLugarSinDuplicarse()
    {
        (ServicioDespacho despacho, ServicioAuditoria auditoria) = Crear();
        Pedido urgente = Fabrica.Pedido(1, Prioridad.Express);
        despacho.RecibirPedido(urgente);
        despacho.RecibirPedido(Fabrica.Pedido(2));
        despacho.ProcesarRecepcion();

        auditoria.Ejecutar(new OperacionCancelarPedido(despacho, 1));
        auditoria.Deshacer(); // nadie miro la cola: sigue fisicamente en el monticulo

        Assert.Equal(2, despacho.PendientesEnCola); // no se reinserto una segunda copia
        Assert.Same(urgente, despacho.DespacharSiguiente());
        Assert.Equal(2, despacho.DespacharSiguiente().Folio);
        Assert.False(despacho.IntentarVerSiguiente(out _));
        Assert.Equal(0, despacho.PedidosDescartados);
    }

    [Fact]
    public void CancelarEnBuffer_ProcesarYDeshacer_VuelveAlBufferComoRegistrado()
    {
        (ServicioDespacho despacho, ServicioAuditoria auditoria) = Crear();
        Pedido pedido = Fabrica.Pedido(1);
        despacho.RecibirPedido(pedido);

        auditoria.Ejecutar(new OperacionCancelarPedido(despacho, 1));
        Assert.Equal(0, despacho.ProcesarRecepcion()); // se descarta del buffer
        auditoria.Deshacer();

        Assert.Equal(EstadoPedido.Registrado, pedido.Estado);
        Assert.Equal(1, despacho.PendientesEnBuffer);
        Assert.Equal(1, despacho.ProcesarRecepcion());
        Assert.Same(pedido, despacho.VerSiguiente());
    }

    [Fact]
    public void DeshacerCancelacion_BufferEstaticoLleno_FallaSinCorromperNada()
    {
        (ServicioDespacho despacho, ServicioAuditoria auditoria) = Crear(new BufferRecepcionEstatico<Pedido>(1));
        Pedido pedido = Fabrica.Pedido(1);
        despacho.RecibirPedido(pedido);
        auditoria.Ejecutar(new OperacionCancelarPedido(despacho, 1));
        despacho.ProcesarRecepcion();          // descartado del buffer
        despacho.RecibirPedido(Fabrica.Pedido(2)); // el buffer vuelve a llenarse

        Assert.Throws<Logistica.Estructuras.Excepciones.DesbordamientoException>(() => auditoria.Deshacer());

        Assert.Equal(EstadoPedido.Cancelado, pedido.Estado);
        Assert.True(auditoria.PuedeDeshacer); // la cancelacion sigue en la pila: se puede reintentar
    }

    [Fact]
    public void RehacerCancelacion_VuelveACancelar()
    {
        (ServicioDespacho despacho, ServicioAuditoria auditoria) = Crear();
        Pedido pedido = Fabrica.Pedido(1);
        despacho.RecibirPedido(pedido);
        despacho.ProcesarRecepcion();
        auditoria.Ejecutar(new OperacionCancelarPedido(despacho, 1));
        auditoria.Deshacer();

        auditoria.Rehacer();

        Assert.Equal(EstadoPedido.Cancelado, pedido.Estado);
        Assert.False(despacho.IntentarVerSiguiente(out _));
    }

    [Fact]
    public void Cancelar_FolioInexistenteOYaCancelado_Lanza()
    {
        (ServicioDespacho despacho, _) = Crear();
        despacho.RecibirPedido(Fabrica.Pedido(1));
        despacho.Cancelar(1, out EstadoPedido anterior);

        Assert.Equal(EstadoPedido.Registrado, anterior);
        Assert.Throws<Logistica.Estructuras.Excepciones.ClaveNoEncontradaException>(() => despacho.Cancelar(99, out _));
        Assert.Throws<Logistica.Dominio.Excepciones.TransicionEstadoInvalidaException>(() => despacho.Cancelar(1, out _));
    }

    [Fact]
    public void RestaurarCancelacion_ArgumentosInvalidos_LanzanReglaDeNegocio()
    {
        (ServicioDespacho despacho, _) = Crear();
        Pedido pedido = Fabrica.Pedido(1);
        despacho.RecibirPedido(pedido);

        Assert.Throws<Logistica.Dominio.Excepciones.ReglaDeNegocioException>(() => despacho.RestaurarCancelacion(pedido, EstadoPedido.Registrado)); // no esta cancelado
        despacho.Cancelar(1, out _);
        Assert.Throws<Logistica.Dominio.Excepciones.ReglaDeNegocioException>(() => despacho.RestaurarCancelacion(pedido, EstadoPedido.EnRuta));
    }
}
