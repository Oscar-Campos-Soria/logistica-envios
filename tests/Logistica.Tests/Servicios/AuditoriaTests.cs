using Logistica.Dominio.Entidades;
using Logistica.Dominio.Enumeraciones;
using Logistica.Dominio.Excepciones;
using Logistica.Estructuras.Excepciones;
using Logistica.Servicios.Auditoria;
using Logistica.Servicios.Despacho;
using Logistica.Tests.Dominio;

namespace Logistica.Tests.Servicios;

public class ServicioAuditoriaTests
{
    private readonly RelojFijo _reloj = new(Fabrica.FechaBase.AddDays(1));

    /// <summary>Operacion de prueba que puede fallar a proposito al ejecutar o al revertir.</summary>
    private sealed class OperacionFalsa : IOperacionRevertible
    {
        public OperacionFalsa(string nombre)
        {
            Descripcion = nombre;
        }

        public string Descripcion { get; }

        public bool FallarAlEjecutar { get; set; }

        public bool FallarAlRevertir { get; set; }

        public int Ejecuciones { get; private set; }

        public int Reversiones { get; private set; }

        public void Ejecutar()
        {
            if (FallarAlEjecutar)
            {
                throw new InvalidOperationException($"Fallo simulado al ejecutar {Descripcion}");
            }

            Ejecuciones++;
        }

        public void Revertir()
        {
            if (FallarAlRevertir)
            {
                throw new InvalidOperationException($"Fallo simulado al revertir {Descripcion}");
            }

            Reversiones++;
        }
    }

    private (ServicioDespacho Despacho, ServicioAuditoria Auditoria) CrearConPedidos(params Pedido[] pedidos)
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
    public void Nuevo_SinHistorial_NoPuedeDeshacerNiRehacer()
    {
        var auditoria = new ServicioAuditoria(_reloj);

        Assert.False(auditoria.PuedeDeshacer);
        Assert.False(auditoria.PuedeRehacer);
        Assert.Equal(500, auditoria.CapacidadHistorial);
        Assert.Throws<EstructuraVaciaException>(() => auditoria.Deshacer());
        Assert.Throws<EstructuraVaciaException>(() => auditoria.Rehacer());
        Assert.Empty(auditoria.Bitacora());
    }

    [Fact]
    public void VaciarHistorial_ConDeshacerYRehacer_ConfirmaTodoYLoAnotaEnLaBitacora()
    {
        var auditoria = new ServicioAuditoria(_reloj);
        auditoria.Ejecutar(new OperacionFalsa("A"));
        auditoria.Ejecutar(new OperacionFalsa("B"));
        auditoria.Deshacer(); // B queda para rehacer

        int confirmadas = auditoria.VaciarHistorial();

        Assert.Equal(2, confirmadas);
        Assert.False(auditoria.PuedeDeshacer);
        Assert.False(auditoria.PuedeRehacer);
        Assert.Throws<EstructuraVaciaException>(() => auditoria.Deshacer());
        RegistroAuditoria ultimo = auditoria.Bitacora()[^1];
        Assert.Equal(TipoRegistroAuditoria.VaciarHistorial, ultimo.Tipo);
        Assert.Equal(4, auditoria.Bitacora().Length); // la bitacora nunca se borra
        Assert.Contains("2 operacion(es)", ultimo.Descripcion);
    }

    [Fact]
    public void VaciarHistorial_SinOperaciones_DevuelveCeroYNoRegistraNada()
    {
        var auditoria = new ServicioAuditoria(_reloj);

        Assert.Equal(0, auditoria.VaciarHistorial());
        Assert.Empty(auditoria.Bitacora());
    }

    [Fact]
    public void Constructor_ArgumentosInvalidos_Lanzan()
    {
        Assert.Throws<ArgumentNullException>(() => new ServicioAuditoria(null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ServicioAuditoria(_reloj, 0));
        Assert.Throws<ArgumentNullException>(() => new ServicioAuditoria(_reloj).Ejecutar(null!));
    }

    [Fact]
    public void DeshacerDespacho_ElPedidoVuelveAlFrenteYASuEstado()
    {
        Pedido urgente = Fabrica.Pedido(1, Prioridad.Express);
        Pedido normal = Fabrica.Pedido(2);
        (ServicioDespacho despacho, ServicioAuditoria auditoria) = CrearConPedidos(urgente, normal);

        auditoria.Ejecutar(new OperacionDespachar(despacho));
        Assert.Equal(EstadoPedido.Despachado, urgente.Estado);
        Assert.Same(normal, despacho.VerSiguiente());

        auditoria.Deshacer();

        Assert.Equal(EstadoPedido.EnColaDespacho, urgente.Estado);
        Assert.Same(urgente, despacho.VerSiguiente()); // regreso al frente
        Assert.Equal(2, despacho.PendientesEnCola);
        Assert.True(auditoria.PuedeRehacer);
    }

    [Fact]
    public void VariosDeshacerYRehacerEncadenados_RestauranElOrdenExacto()
    {
        Pedido[] pedidos = { Fabrica.Pedido(1), Fabrica.Pedido(2, Prioridad.Express), Fabrica.Pedido(3), Fabrica.Pedido(4, Prioridad.Express) };
        (ServicioDespacho despacho, ServicioAuditoria auditoria) = CrearConPedidos(pedidos);
        var operaciones = new OperacionDespachar[3];
        for (int i = 0; i < 3; i++)
        {
            operaciones[i] = new OperacionDespachar(despacho);
            auditoria.Ejecutar(operaciones[i]);
        }

        Assert.Equal(new long[] { 2, 4, 1 }, operaciones.Select(o => o.PedidoDespachado!.Folio).ToArray());

        auditoria.Deshacer();
        auditoria.Deshacer();
        auditoria.Deshacer();
        Assert.Equal(4, despacho.PendientesEnCola);
        Assert.Equal(2, despacho.VerSiguiente().Folio);
        Assert.All(pedidos, p => Assert.Equal(EstadoPedido.EnColaDespacho, p.Estado));
        Assert.Equal(3, auditoria.CantidadRehacer);

        auditoria.Rehacer();
        auditoria.Rehacer();
        Assert.Equal(1, despacho.VerSiguiente().Folio); // se rehicieron los despachos de 2 y 4
        Assert.Equal(EstadoPedido.Despachado, pedidos[1].Estado);
        Assert.Equal(EstadoPedido.Despachado, pedidos[3].Estado);
        Assert.Equal(2, auditoria.CantidadDeshacer);
        Assert.Equal(1, auditoria.CantidadRehacer);

        auditoria.Deshacer(); // deshace el despacho de 4
        Assert.Equal(4, despacho.VerSiguiente().Folio);
    }

    [Fact]
    public void OperacionNueva_InvalidaElRehacer()
    {
        (ServicioDespacho despacho, ServicioAuditoria auditoria) = CrearConPedidos(Fabrica.Pedido(1), Fabrica.Pedido(2));
        auditoria.Ejecutar(new OperacionDespachar(despacho));
        auditoria.Deshacer();
        Assert.True(auditoria.PuedeRehacer);

        auditoria.Ejecutar(new OperacionFalsa("nueva"));

        Assert.False(auditoria.PuedeRehacer);
        Assert.Throws<EstructuraVaciaException>(() => auditoria.Rehacer());
    }

    [Fact]
    public void HistorialLleno_LanzaDesbordamientoAntesDeEjecutar()
    {
        var auditoria = new ServicioAuditoria(_reloj, capacidadHistorial: 2);
        auditoria.Ejecutar(new OperacionFalsa("a"));
        auditoria.Ejecutar(new OperacionFalsa("b"));
        var tercera = new OperacionFalsa("c");

        Assert.Throws<DesbordamientoException>(() => auditoria.Ejecutar(tercera));

        Assert.Equal(0, tercera.Ejecuciones); // la operacion NO ocurrio
        Assert.Equal(2, auditoria.CantidadDeshacer);
        Assert.Equal(2, auditoria.Bitacora().Length);
    }

    [Fact]
    public void HistorialLleno_TrasDeshacerVuelveAAdmitir()
    {
        var auditoria = new ServicioAuditoria(_reloj, capacidadHistorial: 1);
        auditoria.Ejecutar(new OperacionFalsa("a"));
        auditoria.Deshacer();

        auditoria.Ejecutar(new OperacionFalsa("b"));

        Assert.Equal(1, auditoria.CantidadDeshacer);
        Assert.False(auditoria.PuedeRehacer);
    }

    [Fact]
    public void OperacionQueFallaAlEjecutar_NoSeApilaNiBorraElRehacer()
    {
        var auditoria = new ServicioAuditoria(_reloj);
        auditoria.Ejecutar(new OperacionFalsa("a"));
        auditoria.Ejecutar(new OperacionFalsa("b"));
        auditoria.Deshacer(); // "b" queda para rehacer

        Assert.Throws<InvalidOperationException>(() => auditoria.Ejecutar(new OperacionFalsa("rota") { FallarAlEjecutar = true }));

        Assert.Equal(1, auditoria.CantidadDeshacer);
        Assert.Equal(1, auditoria.CantidadRehacer); // la operacion fallida no invalido el rehacer
        Assert.Equal("b", auditoria.Rehacer().Descripcion);
        Assert.DoesNotContain(auditoria.Bitacora(), r => r.Descripcion == "rota");
    }

    [Fact]
    public void OperacionQueFallaAlRevertir_SigueEnLaCimaDeDeshacer()
    {
        var auditoria = new ServicioAuditoria(_reloj);
        var operacion = new OperacionFalsa("a") { FallarAlRevertir = true };
        auditoria.Ejecutar(operacion);

        Assert.Throws<InvalidOperationException>(() => auditoria.Deshacer());

        Assert.Equal(1, auditoria.CantidadDeshacer);
        Assert.False(auditoria.PuedeRehacer);

        operacion.FallarAlRevertir = false; // corregida la causa, se puede reintentar
        Assert.Same(operacion, auditoria.Deshacer());
        Assert.Equal(1, operacion.Reversiones);
    }

    [Fact]
    public void OperacionQueFallaAlRehacer_SigueEnLaCimaDeRehacer()
    {
        var auditoria = new ServicioAuditoria(_reloj);
        var operacion = new OperacionFalsa("a");
        auditoria.Ejecutar(operacion);
        auditoria.Deshacer();
        operacion.FallarAlEjecutar = true;

        Assert.Throws<InvalidOperationException>(() => auditoria.Rehacer());

        Assert.Equal(0, auditoria.CantidadDeshacer);
        Assert.Equal(1, auditoria.CantidadRehacer);
    }

    [Fact]
    public void RehacerDespacho_SiLlegoUnPedidoMasUrgente_SeRechazaSinCambios()
    {
        Pedido normal = Fabrica.Pedido(1);
        (ServicioDespacho despacho, ServicioAuditoria auditoria) = CrearConPedidos(normal);
        auditoria.Ejecutar(new OperacionDespachar(despacho));
        auditoria.Deshacer();

        Pedido urgente = Fabrica.Pedido(2, Prioridad.Express);
        despacho.RecibirPedido(urgente);
        despacho.ProcesarRecepcion();

        Assert.Throws<ReglaDeNegocioException>(() => auditoria.Rehacer());

        Assert.Equal(EstadoPedido.EnColaDespacho, normal.Estado);
        Assert.Equal(EstadoPedido.EnColaDespacho, urgente.Estado);
        Assert.Equal(2, despacho.PendientesEnCola);
        Assert.True(auditoria.PuedeRehacer);
    }

    [Fact]
    public void CambiarEstado_DeshacerUnaCancelacion_RestauraElEstadoAunqueNoSeaTransicionNormal()
    {
        Pedido pedido = Fabrica.Pedido(1);
        var auditoria = new ServicioAuditoria(_reloj);

        auditoria.Ejecutar(new OperacionCambiarEstado(pedido, EstadoPedido.Cancelado));
        Assert.Equal(EstadoPedido.Cancelado, pedido.Estado);

        auditoria.Deshacer(); // Cancelado -> Registrado no existe en la matriz: se usa la reversion
        Assert.Equal(EstadoPedido.Registrado, pedido.Estado);

        auditoria.Rehacer();
        Assert.Equal(EstadoPedido.Cancelado, pedido.Estado);
    }

    [Fact]
    public void CambiarEstado_TransicionInvalida_NoSeApila()
    {
        Pedido pedido = Fabrica.Pedido(1);
        var auditoria = new ServicioAuditoria(_reloj);

        Assert.Throws<TransicionEstadoInvalidaException>(() => auditoria.Ejecutar(new OperacionCambiarEstado(pedido, EstadoPedido.EnRuta)));

        Assert.False(auditoria.PuedeDeshacer);
        Assert.Equal(EstadoPedido.Registrado, pedido.Estado);
    }

    [Fact]
    public void CambiarEstado_PedidoModificadoFueraDeLaAuditoria_NoSeRevierteYSigueApilado()
    {
        Pedido pedido = Fabrica.Pedido(1);
        var auditoria = new ServicioAuditoria(_reloj);
        auditoria.Ejecutar(new OperacionCambiarEstado(pedido, EstadoPedido.EnColaDespacho));
        pedido.CambiarEstado(EstadoPedido.Despachado); // cambio por fuera

        Assert.Throws<ReglaDeNegocioException>(() => auditoria.Deshacer());

        Assert.Equal(EstadoPedido.Despachado, pedido.Estado);
        Assert.True(auditoria.PuedeDeshacer);
    }

    [Fact]
    public void Operaciones_RevertirSinEjecutar_LanzanReglaDeNegocio()
    {
        (ServicioDespacho despacho, _) = CrearConPedidos(Fabrica.Pedido(1));

        Assert.Throws<ReglaDeNegocioException>(() => new OperacionDespachar(despacho).Revertir());
        Assert.Throws<ReglaDeNegocioException>(() => new OperacionCambiarEstado(Fabrica.Pedido(2), EstadoPedido.Cancelado).Revertir());
    }

    [Fact]
    public void Bitacora_RegistraEjecutarDeshacerYRehacerConFechaYConsecutivo()
    {
        (ServicioDespacho despacho, ServicioAuditoria auditoria) = CrearConPedidos(Fabrica.Pedido(1), Fabrica.Pedido(2));
        DateTime t0 = _reloj.Ahora;

        auditoria.Ejecutar(new OperacionDespachar(despacho));
        _reloj.Avanzar(TimeSpan.FromMinutes(5));
        auditoria.Deshacer();
        _reloj.Avanzar(TimeSpan.FromMinutes(5));
        auditoria.Rehacer();

        RegistroAuditoria[] bitacora = auditoria.Bitacora();
        Assert.Equal(new[] { 1, 2, 3 }, bitacora.Select(r => r.Numero).ToArray());
        Assert.Equal(
            new[] { TipoRegistroAuditoria.Ejecutar, TipoRegistroAuditoria.Deshacer, TipoRegistroAuditoria.Rehacer },
            bitacora.Select(r => r.Tipo).ToArray());
        Assert.Equal(new[] { t0, t0.AddMinutes(5), t0.AddMinutes(10) }, bitacora.Select(r => r.Fecha).ToArray());
        Assert.All(bitacora, r => Assert.Equal("Despachar pedido 1 (Estandar)", r.Descripcion));
    }

    [Fact]
    public void Bitacora_EsUnaCopiaYSoloCrece()
    {
        var auditoria = new ServicioAuditoria(_reloj);
        auditoria.Ejecutar(new OperacionFalsa("a"));

        RegistroAuditoria[] copia = auditoria.Bitacora();
        copia[0] = default;
        auditoria.Deshacer();

        RegistroAuditoria[] actual = auditoria.Bitacora();
        Assert.Equal(2, actual.Length);
        Assert.Equal("a", actual[0].Descripcion);
    }
}
