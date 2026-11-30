using Logistica.Dominio.Entidades;
using Logistica.Dominio.Enumeraciones;
using Logistica.Dominio.Excepciones;
using Logistica.Estructuras.Excepciones;
using Logistica.Servicios.Despacho;
using Logistica.Tests.Dominio;

namespace Logistica.Tests.Servicios;

public class BufferRecepcionTests
{
    [Fact]
    public void Estatico_Lleno_RechazaConDesbordamientoYConservaLoRecibido()
    {
        var buffer = new BufferRecepcionEstatico<Pedido>(2);
        buffer.Recibir(Fabrica.Pedido(1));
        buffer.Recibir(Fabrica.Pedido(2));

        Assert.True(buffer.EstaLleno);
        Assert.Throws<DesbordamientoException>(() => buffer.Recibir(Fabrica.Pedido(3)));
        Assert.Equal(2, buffer.Contar);
        Assert.Equal(1, buffer.Extraer().Folio);
        buffer.Recibir(Fabrica.Pedido(3)); // tras liberar un lugar ya cabe
        Assert.Equal(2, buffer.Extraer().Folio);
        Assert.Equal(3, buffer.Extraer().Folio);
        Assert.True(buffer.EstaVacio);
    }

    [Fact]
    public void Estatico_CapacidadInvalida_LanzaArgumentOutOfRange()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new BufferRecepcionEstatico<Pedido>(0));
    }

    [Fact]
    public void Dinamico_10000Pedidos_SinTopeYEnOrdenFifo()
    {
        var buffer = new BufferRecepcionDinamico<Pedido>();
        for (int i = 1; i <= 10_000; i++)
        {
            buffer.Recibir(Fabrica.Pedido(i));
        }

        Assert.Equal(10_000, buffer.Contar);
        for (int i = 1; i <= 10_000; i++)
        {
            Assert.Equal(i, buffer.Extraer().Folio);
        }

        Assert.True(buffer.EstaVacio);
    }

    public static TheoryData<string> Buffers => new() { "estatico", "dinamico" };

    private static IBufferRecepcion<Pedido> Crear(string tipo) =>
        tipo == "estatico" ? new BufferRecepcionEstatico<Pedido>(8) : new BufferRecepcionDinamico<Pedido>();

    [Theory]
    [MemberData(nameof(Buffers))]
    public void Extraer_BufferVacio_LanzaEstructuraVacia(string tipo)
    {
        Assert.Throws<EstructuraVaciaException>(() => Crear(tipo).Extraer());
    }
}

public class ServicioDespachoTests
{
    private readonly RelojFijo _reloj = new(Fabrica.FechaBase.AddDays(1));

    private ServicioDespacho Crear(IBufferRecepcion<Pedido>? buffer = null) =>
        new(buffer ?? new BufferRecepcionDinamico<Pedido>(), _reloj);

    private static void RecibirTodos(ServicioDespacho despacho, params Pedido[] pedidos)
    {
        foreach (Pedido p in pedidos)
        {
            despacho.RecibirPedido(p);
        }
    }

    [Fact]
    public void RecibirPedido_QuedaEnBufferRegistrado()
    {
        ServicioDespacho despacho = Crear();
        Pedido pedido = Fabrica.Pedido(1);

        despacho.RecibirPedido(pedido);

        Assert.Equal(1, despacho.PendientesEnBuffer);
        Assert.Equal(0, despacho.PendientesEnCola);
        Assert.Equal(EstadoPedido.Registrado, pedido.Estado);
    }

    [Fact]
    public void RecibirPedido_NoRegistradoODuplicado_LanzaReglaDeNegocio()
    {
        ServicioDespacho despacho = Crear();
        Pedido cancelado = Fabrica.Pedido(1);
        cancelado.CambiarEstado(EstadoPedido.Cancelado);
        Pedido pedido = Fabrica.Pedido(2);
        despacho.RecibirPedido(pedido);

        Assert.Throws<ReglaDeNegocioException>(() => despacho.RecibirPedido(cancelado));
        Assert.Throws<ReglaDeNegocioException>(() => despacho.RecibirPedido(pedido));
        Assert.Throws<ArgumentNullException>(() => despacho.RecibirPedido(null!));
        Assert.Equal(1, despacho.PendientesEnBuffer);
    }

    [Fact]
    public void RecibirPedido_BufferEstaticoLleno_ContrapresionSinRegistrarElPedido()
    {
        ServicioDespacho despacho = Crear(new BufferRecepcionEstatico<Pedido>(2));
        RecibirTodos(despacho, Fabrica.Pedido(1), Fabrica.Pedido(2));
        Pedido rechazado = Fabrica.Pedido(3);

        Assert.Throws<DesbordamientoException>(() => despacho.RecibirPedido(rechazado));

        despacho.ProcesarRecepcion();      // se libera el buffer
        despacho.RecibirPedido(rechazado); // y ahora entra (no quedo marcado como "ya recibido")
        Assert.Equal(1, despacho.PendientesEnBuffer);
    }

    [Fact]
    public void ProcesarRecepcion_PasaTodoALaColaEnEstadoEnColaDespacho()
    {
        ServicioDespacho despacho = Crear();
        Pedido a = Fabrica.Pedido(1);
        Pedido b = Fabrica.Pedido(2);
        RecibirTodos(despacho, a, b);

        Assert.Equal(2, despacho.ProcesarRecepcion());

        Assert.Equal(0, despacho.PendientesEnBuffer);
        Assert.Equal(2, despacho.PendientesEnCola);
        Assert.Equal(EstadoPedido.EnColaDespacho, a.Estado);
        Assert.Equal(EstadoPedido.EnColaDespacho, b.Estado);
        Assert.Equal(0, despacho.ProcesarRecepcion()); // buffer vacio
    }

    [Fact]
    public void Despachar_ExpressAntesQueEstandarYFifoDentroDeCadaPrioridad()
    {
        ServicioDespacho despacho = Crear();
        RecibirTodos(
            despacho,
            Fabrica.Pedido(1, Prioridad.Estandar),
            Fabrica.Pedido(2, Prioridad.Express),
            Fabrica.Pedido(3, Prioridad.Estandar),
            Fabrica.Pedido(4, Prioridad.Express),
            Fabrica.Pedido(5, Prioridad.Express));
        despacho.ProcesarRecepcion();

        var orden = new long[5];
        for (int i = 0; i < 5; i++)
        {
            orden[i] = despacho.DespacharSiguiente().Folio;
        }

        Assert.Equal(new long[] { 2, 4, 5, 1, 3 }, orden);
    }

    [Fact]
    public void Despachar_MismaPrioridadYFecha_DesempataPorFolio()
    {
        ServicioDespacho despacho = Crear();
        DateTime misma = Fabrica.FechaBase;
        RecibirTodos(despacho, Fabrica.Pedido(30, fecha: misma), Fabrica.Pedido(10, fecha: misma), Fabrica.Pedido(20, fecha: misma));
        despacho.ProcesarRecepcion();

        Assert.Equal(10, despacho.DespacharSiguiente().Folio);
        Assert.Equal(20, despacho.DespacharSiguiente().Folio);
        Assert.Equal(30, despacho.DespacharSiguiente().Folio);
    }

    [Fact]
    public void DespacharSiguiente_CambiaEstadoYRegistraLaHora()
    {
        ServicioDespacho despacho = Crear();
        despacho.RecibirPedido(Fabrica.Pedido(1));
        despacho.ProcesarRecepcion();
        Assert.Null(despacho.FechaUltimoDespacho);

        Pedido despachado = despacho.DespacharSiguiente();

        Assert.Equal(EstadoPedido.Despachado, despachado.Estado);
        Assert.Equal(_reloj.Ahora, despacho.FechaUltimoDespacho);
        Assert.Equal(0, despacho.PendientesEnCola);
    }

    [Fact]
    public void DespacharYVerSiguiente_ColaVacia_LanzanEstructuraVacia()
    {
        ServicioDespacho despacho = Crear();
        despacho.RecibirPedido(Fabrica.Pedido(1)); // en el buffer, pero sin procesar

        Assert.Throws<EstructuraVaciaException>(() => despacho.DespacharSiguiente());
        Assert.Throws<EstructuraVaciaException>(() => despacho.VerSiguiente());
    }

    [Fact]
    public void VerSiguiente_NoSacaElPedido()
    {
        ServicioDespacho despacho = Crear();
        RecibirTodos(despacho, Fabrica.Pedido(1), Fabrica.Pedido(2, Prioridad.Express));
        despacho.ProcesarRecepcion();

        Assert.Equal(2, despacho.VerSiguiente().Folio);
        Assert.Equal(2, despacho.VerSiguiente().Folio);
        Assert.Equal(2, despacho.PendientesEnCola);
    }

    [Fact]
    public void PedidoCanceladoEnLaCola_SeDescartaAlLlegarAlFrente()
    {
        ServicioDespacho despacho = Crear();
        Pedido urgente = Fabrica.Pedido(1, Prioridad.Express);
        Pedido normal = Fabrica.Pedido(2);
        RecibirTodos(despacho, urgente, normal);
        despacho.ProcesarRecepcion();

        urgente.CambiarEstado(EstadoPedido.Cancelado);

        Assert.Equal(2, despacho.DespacharSiguiente().Folio);
        Assert.Equal(1, despacho.PedidosDescartados);
        Assert.Equal(EstadoPedido.Cancelado, urgente.Estado);
    }

    [Fact]
    public void PedidoCanceladoEnElBuffer_NoEntraALaCola()
    {
        ServicioDespacho despacho = Crear();
        Pedido cancelado = Fabrica.Pedido(1);
        RecibirTodos(despacho, cancelado, Fabrica.Pedido(2));
        cancelado.CambiarEstado(EstadoPedido.Cancelado);

        Assert.Equal(1, despacho.ProcesarRecepcion());
        Assert.Equal(1, despacho.PedidosDescartados);
        Assert.Equal(2, despacho.VerSiguiente().Folio);
    }

    [Fact]
    public void Reencolar_EstadoIncorrectoODuplicado_LanzaReglaDeNegocio()
    {
        ServicioDespacho despacho = Crear();
        despacho.RecibirPedido(Fabrica.Pedido(1));
        despacho.ProcesarRecepcion();
        Pedido enCola = despacho.VerSiguiente();

        Assert.Throws<ReglaDeNegocioException>(() => despacho.Reencolar(enCola)); // ya esta en la cola
        Assert.Throws<ReglaDeNegocioException>(() => despacho.Reencolar(Fabrica.Pedido(9))); // Registrado
        Assert.Throws<ArgumentNullException>(() => despacho.Reencolar(null!));
    }

    [Fact]
    public void Constructor_ArgumentosNulos_LanzanArgumentNull()
    {
        Assert.Throws<ArgumentNullException>(() => new ServicioDespacho(null!, _reloj));
        Assert.Throws<ArgumentNullException>(() => new ServicioDespacho(new BufferRecepcionDinamico<Pedido>(), null!));
    }

    [Theory]
    [InlineData("estatico")]
    [InlineData("dinamico")]
    public void Propiedad_10000PedidosAleatorios_SeDespachanEnElOrdenDeLaClave(string tipoBuffer)
    {
        const int n = 10_000;
        IBufferRecepcion<Pedido> buffer = tipoBuffer == "estatico" ? new BufferRecepcionEstatico<Pedido>(n) : new BufferRecepcionDinamico<Pedido>();
        ServicioDespacho despacho = Crear(buffer);
        var azar = new Random(20261129);
        var pedidos = new Pedido[n];
        for (int i = 0; i < n; i++)
        {
            // fechas con muchos empates (60 minutos distintos) para ejercitar el desempate por folio
            pedidos[i] = Fabrica.Pedido(i + 1, (Prioridad)azar.Next(2), fecha: Fabrica.FechaBase.AddMinutes(azar.Next(60)));
            despacho.RecibirPedido(pedidos[i]);
        }

        Assert.Equal(n, despacho.ProcesarRecepcion());

        long[] esperado = pedidos.OrderBy(p => p.Prioridad).ThenBy(p => p.FechaRegistro).ThenBy(p => p.Folio).Select(p => p.Folio).ToArray();
        var real = new long[n];
        for (int i = 0; i < n; i++)
        {
            real[i] = despacho.DespacharSiguiente().Folio;
        }

        Assert.Equal(esperado, real);
    }
}
