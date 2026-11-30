using System.Runtime.CompilerServices;
using Logistica.Consola;
using Logistica.Dominio.Entidades;
using Logistica.Dominio.Enumeraciones;
using Logistica.Servicios.AsignacionCarga;
using Logistica.Servicios.Auditoria;
using Xunit.Abstractions;

namespace Logistica.Tests.Servicios;

/// <summary>
/// Estabilidad de memoria de un mismo <see cref="ContextoAplicacion"/> sometido a miles de ciclos de vida de pedidos, y
/// prueba con <see cref="WeakReference"/> de que los pedidos que ya terminaron (cancelados o entregados y descargados) no
/// quedan retenidos por ninguna estructura.
/// </summary>
/// <remarks>
/// <para>Ciclo: recibir -&gt; procesar -&gt; asignar -&gt; deshacer -&gt; rehacer -&gt; deshacer (descarga) -&gt; cancelar.
/// El segundo deshacer es obligatorio: AsignadoAVehiculo -&gt; Cancelado no es una transicion valida, asi que el pedido
/// primero se descarga del vehiculo. La cancelacion se hace con <c>ServicioDespacho.Cancelar</c> (lo mismo que ejecuta
/// <c>OperacionCancelarPedido</c>) para que el historial de deshacer no crezca: con la auditoria, cada cancelacion dejaria
/// una entrada y el historial (acotado a 500) se llenaria en el ciclo 500, por diseno.</para>
/// <para><see cref="GC.GetTotalMemory"/> mide TODO el proceso: la clase corre en una coleccion sin paralelismo para que
/// las demas pruebas no asignen memoria mientras se mide.</para>
/// <para>Retencion POR DISENO que se descuenta del crecimiento medido: el catalogo conserva cada paquete registrado
/// (es el indice historico de guias; se calibra midiendolo) y la bitacora conserva cada registro (traza inmutable; se
/// calcula exacto a partir de sus cadenas y de la capacidad de su arreglo).</para>
/// </remarks>
[Collection(ColeccionSinParalelismo.Nombre)]
public class EstabilidadMemoriaTests
{
    private const int CiclosTotales = 2_000;
    private const int CicloPrimeraMedicion = 200;
    private const int CiclosMedidos = CiclosTotales - CicloPrimeraMedicion;
    private const double PesoKg = 5.0;

    private readonly ITestOutputHelper _salida;

    public EstabilidadMemoriaTests(ITestOutputHelper salida)
    {
        _salida = salida;
    }

    /// <summary>
    /// Entre los ciclos 200 y 2 000 la memoria viva solo puede crecer lo que se retiene POR DISENO (paquetes en el catalogo
    /// y entradas de la bitacora), mas un margen. Umbral: el residual debe ser menor que la MITAD de lo que costaria retener
    /// un solo pedido por ciclo (medido en la misma ejecucion), asi una fuga de un pedido por ciclo hace fallar la prueba.
    /// </summary>
    [Fact]
    public void CiclosDeVida_DosMilSobreElMismoContexto_MemoriaSoloCreceLoRetenidoPorDiseno()
    {
        var contexto = new ContextoAplicacion(TipoBuffer.Dinamico, semilla: 7, reloj: new RelojFijo(new DateTime(2026, 11, 29, 8, 0, 0)));
        Cliente cliente = contexto.Clientes.Todos()[0];

        long memoria200 = 0;
        int bitacora200 = 0;
        int catalogo200 = 0;
        for (int ciclo = 1; ciclo <= CiclosTotales; ciclo++)
        {
            EjecutarCiclo(contexto, cliente);
            if (ciclo == CicloPrimeraMedicion)
            {
                memoria200 = GC.GetTotalMemory(forceFullCollection: true);
                bitacora200 = contexto.Auditoria.Bitacora().Length;
                catalogo200 = contexto.Catalogo.Contar;
            }
        }

        long memoria2000 = GC.GetTotalMemory(forceFullCollection: true);
        RegistroAuditoria[] bitacora = contexto.Auditoria.Bitacora();
        int paquetesNuevos = contexto.Catalogo.Contar - catalogo200;
        Assert.Equal(CiclosMedidos, paquetesNuevos);
        Assert.Equal(4 * CiclosMedidos, bitacora.Length - bitacora200); // asignar, deshacer, rehacer, deshacer

        // El estado operativo vuelve a cero en cada ciclo: nada se acumula en buffer, cola, vehiculos ni historial.
        Assert.Equal(0, contexto.Despacho.PendientesEnBuffer);
        Assert.Equal(0, contexto.Despacho.CantidadPendientesDeCarga);
        Assert.All(contexto.Flota, v => Assert.Equal(0, v.CantidadPedidos));
        Assert.Equal(0, contexto.Auditoria.CantidadDeshacer);
        Assert.True(contexto.Auditoria.CantidadRehacer <= 1);

        (long bytesCatalogo, long bytesPorPedido) = Calibrar(CiclosMedidos);
        long bytesBitacora = BytesBitacora(bitacora, bitacora200);
        long crecimiento = memoria2000 - memoria200;
        long residual = crecimiento - bytesCatalogo - bytesBitacora;
        long umbral = bytesPorPedido * CiclosMedidos / 2;
        _salida.WriteLine($"memoria viva: ciclo {CicloPrimeraMedicion} = {memoria200:N0} B, ciclo {CiclosTotales} = {memoria2000:N0} B, crecimiento = {crecimiento:N0} B");
        _salida.WriteLine($"por diseno: catalogo {paquetesNuevos} paquetes = {bytesCatalogo:N0} B; bitacora {bitacora.Length - bitacora200} entradas = {bytesBitacora:N0} B");
        _salida.WriteLine($"residual = {residual:N0} B ({(double)residual / CiclosMedidos:0.0} B/ciclo); un pedido retenido cuesta {bytesPorPedido:N0} B -> umbral = {umbral:N0} B");

        Assert.True(
            residual < umbral,
            $"Residual {residual:N0} B entre los ciclos {CicloPrimeraMedicion} y {CiclosTotales} (umbral {umbral:N0} B): algo retiene memoria por ciclo.");
    }

    /// <summary>
    /// Mide en este mismo proceso (a) lo que ocupan <paramref name="n"/> paquetes registrados en un catalogo nuevo (paquete,
    /// cadenas y nodos de la tabla hash y del AVL) y (b) lo que ocupa UN pedido de un paquete sin contar el paquete.
    /// </summary>
    private static (long BytesCatalogo, long BytesPorPedido) Calibrar(int n)
    {
        var generador = new Logistica.Servicios.Simulacion.GeneradorDatos(99, new RelojFijo(new DateTime(2026, 11, 29)));
        Cliente cliente = generador.GenerarClientes(1)[0];
        var catalogo = new Logistica.Servicios.Catalogo.ServicioCatalogo();

        long antes = GC.GetTotalMemory(forceFullCollection: true);
        long conPedidos = CrearPedidosYRegistrarPaquetes(generador, cliente, catalogo, n);
        long sinPedidos = GC.GetTotalMemory(forceFullCollection: true); // los pedidos ya no son alcanzables
        GC.KeepAlive(catalogo);
        return (sinPedidos - antes, (conPedidos - sinPedidos) / n);
    }

    /// <summary>Crea n pedidos, registra sus paquetes y mide la memoria MIENTRAS los pedidos siguen vivos.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long CrearPedidosYRegistrarPaquetes(
        Logistica.Servicios.Simulacion.GeneradorDatos generador, Cliente cliente, Logistica.Servicios.Catalogo.ServicioCatalogo catalogo, int n)
    {
        var pedidos = new Pedido[n];
        for (int i = 0; i < n; i++)
        {
            pedidos[i] = generador.CrearPedido(cliente, new[] { PesoKg }, new[] { Prioridad.Estandar });
            foreach (Paquete paquete in pedidos[i].Paquetes())
            {
                catalogo.Registrar(paquete);
            }
        }

        long memoria = GC.GetTotalMemory(forceFullCollection: true);
        GC.KeepAlive(pedidos);
        return memoria;
    }

    /// <summary>
    /// Bytes exactos que agregan a la bitacora las entradas desde <paramref name="desde"/>: sus cadenas de descripcion
    /// (24 B de encabezado + 2 B por caracter, redondeado a 8) y el crecimiento del arreglo (capacidad 4 que se duplica).
    /// </summary>
    private static long BytesBitacora(RegistroAuditoria[] bitacora, int desde)
    {
        long cadenas = 0;
        for (int i = desde; i < bitacora.Length; i++)
        {
            cadenas += (22 + (2L * bitacora[i].Descripcion.Length) + 7) / 8 * 8;
        }

        long ranura = Unsafe.SizeOf<RegistroAuditoria>();
        return cadenas + ((Capacidad(bitacora.Length) - Capacidad(desde)) * ranura);
    }

    private static long Capacidad(int elementos)
    {
        long capacidad = 4;
        while (capacidad < elementos)
        {
            capacidad *= 2;
        }

        return capacidad;
    }

    [Fact]
    public void PedidosCancelados_TrasDescargarse_NoQuedanRetenidos()
    {
        var contexto = new ContextoAplicacion(TipoBuffer.Estatico, semilla: 7, reloj: new RelojFijo(new DateTime(2026, 11, 29, 8, 0, 0)));
        Cliente cliente = contexto.Clientes.Todos()[0];

        WeakReference[] cancelados = CiclosConReferencias(contexto, cliente, 20);
        EjecutarCiclo(contexto, cliente); // su asignar vacia la pila de rehacer, que guardaba la ultima asignacion
        WeakReference vivo = RecibirSinProcesar(contexto, cliente);
        RecolectarTodo();

        for (int i = 0; i < cancelados.Length; i++)
        {
            Assert.False(cancelados[i].IsAlive, $"El pedido cancelado del ciclo {i + 1} sigue retenido.");
        }

        Assert.True(vivo.IsAlive, "Control: un pedido que sigue en el buffer debe seguir vivo.");
    }

    [Fact]
    public void PedidosEntregados_TrasDescargarse_NoQuedanRetenidos()
    {
        var contexto = new ContextoAplicacion(TipoBuffer.Dinamico, semilla: 7, reloj: new RelojFijo(new DateTime(2026, 11, 29, 8, 0, 0)));
        Cliente cliente = contexto.Clientes.Todos()[0];

        WeakReference[] entregados = EntregarSinHistorial(contexto, cliente, 10);
        WeakReference enHistorial = EntregarConHistorial(contexto, cliente);
        RecolectarTodo();

        for (int i = 0; i < entregados.Length; i++)
        {
            Assert.False(entregados[i].IsAlive, $"El pedido entregado {i + 1} sigue retenido.");
        }

        // Retencion acotada y documentada: el historial de deshacer conserva la operacion (y su pedido) hasta
        // CapacidadHistorial entradas.
        Assert.True(enHistorial.IsAlive, "Control: el pedido cuya asignacion sigue en el historial de deshacer debe seguir vivo.");
        Assert.Equal(1, contexto.Auditoria.CantidadDeshacer);
    }

    /// <summary>
    /// Reparto completo (asignar, iniciar ruta, confirmar cada entrega, finalizar ruta) y despues
    /// <c>ServicioAuditoria.VaciarHistorial</c>: ni el vehiculo, ni el reparto (que solo CUENTA los entregados y guarda
    /// recorridos de nodos), ni el despacho conservan los pedidos entregados.
    /// </summary>
    [Fact]
    public void PedidosEntregadosPorElReparto_ConLaAuditoriaVaciada_NoQuedanRetenidos()
    {
        var contexto = new ContextoAplicacion(TipoBuffer.Dinamico, semilla: 7, reloj: new RelojFijo(new DateTime(2026, 11, 29, 8, 0, 0)));

        WeakReference[] entregados = RepartirYEntregar(contexto, 6);
        int confirmadas = contexto.Auditoria.VaciarHistorial();
        WeakReference vivo = RecibirSinProcesar(contexto, contexto.Clientes.Todos()[0]);
        RecolectarTodo();

        Assert.True(confirmadas > 0);
        for (int i = 0; i < entregados.Length; i++)
        {
            Assert.False(entregados[i].IsAlive, $"El pedido entregado {i + 1} sigue retenido.");
        }

        Assert.Equal(entregados.Length, contexto.Reparto.CantidadEntregados);
        Assert.All(contexto.Flota, v => Assert.Equal(EstadoVehiculo.EnBase, v.Estado));
        Assert.True(vivo.IsAlive, "Control: un pedido que sigue en el buffer debe seguir vivo.");
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference[] RepartirYEntregar(ContextoAplicacion contexto, int pedidos)
    {
        Cliente cliente = contexto.Clientes.Todos()[0];
        var referencias = new WeakReference[pedidos];
        var folios = new long[pedidos];
        for (int i = 0; i < pedidos; i++)
        {
            Pedido pedido = contexto.Generador.CrearPedido(cliente, new[] { PesoKg }, new[] { Prioridad.Estandar });
            referencias[i] = new WeakReference(pedido);
            folios[i] = pedido.Folio;
            contexto.Registro.Registrar(pedido);
        }

        contexto.Despacho.ProcesarRecepcion();
        Assert.Equal(pedidos, contexto.Asignacion.AsignarPendientes().Asignaciones.Length);
        foreach (Vehiculo vehiculo in contexto.Flota)
        {
            if (vehiculo.CantidadPedidos > 0)
            {
                contexto.Reparto.IniciarRuta(vehiculo.Placa);
            }
        }

        foreach (long folio in folios)
        {
            contexto.Reparto.ConfirmarEntrega(folio);
        }

        foreach (Vehiculo vehiculo in contexto.Flota)
        {
            if (vehiculo.Estado == EstadoVehiculo.EnRuta)
            {
                contexto.Reparto.FinalizarRuta(vehiculo.Placa);
            }
        }

        return referencias;
    }

    private static void EjecutarCiclo(ContextoAplicacion contexto, Cliente cliente)
    {
        Pedido pedido = contexto.Generador.CrearPedido(cliente, new[] { PesoKg }, new[] { Prioridad.Estandar });
        contexto.Registro.Registrar(pedido);                          // recibir
        Assert.Equal(1, contexto.Despacho.ProcesarRecepcion());        // procesar
        ResultadoAsignacion resultado = contexto.Asignacion.AsignarPendientes(); // asignar
        Assert.Single(resultado.Asignaciones);
        contexto.Auditoria.Deshacer();                                 // deshacer: vuelve a la cola
        contexto.Auditoria.Rehacer();                                  // rehacer: otra vez en el vehiculo
        contexto.Auditoria.Deshacer();                                 // descarga (requisito para cancelar)
        contexto.Despacho.Cancelar(pedido.Folio, out _);               // cancelar
        Assert.Equal(EstadoPedido.Cancelado, pedido.Estado);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference[] CiclosConReferencias(ContextoAplicacion contexto, Cliente cliente, int ciclos)
    {
        var referencias = new WeakReference[ciclos];
        for (int i = 0; i < ciclos; i++)
        {
            Pedido pedido = contexto.Generador.CrearPedido(cliente, new[] { PesoKg }, new[] { Prioridad.Estandar });
            referencias[i] = new WeakReference(pedido);
            contexto.Registro.Registrar(pedido);
            contexto.Despacho.ProcesarRecepcion();
            contexto.Asignacion.AsignarPendientes();
            contexto.Auditoria.Deshacer();
            contexto.Auditoria.Rehacer();
            contexto.Auditoria.Deshacer();
            contexto.Despacho.Cancelar(pedido.Folio, out _);
        }

        return referencias;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference RecibirSinProcesar(ContextoAplicacion contexto, Cliente cliente)
    {
        Pedido pedido = contexto.Generador.CrearPedido(cliente, new[] { 1.0 }, new[] { Prioridad.Express });
        contexto.Registro.Registrar(pedido);
        return new WeakReference(pedido);
    }

    /// <summary>Asigna ejecutando la operacion directamente (sin historial), entrega y descarga del vehiculo.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference[] EntregarSinHistorial(ContextoAplicacion contexto, Cliente cliente, int pedidos)
    {
        var referencias = new WeakReference[pedidos];
        Vehiculo vehiculo = contexto.Flota[0];
        for (int i = 0; i < pedidos; i++)
        {
            Pedido pedido = contexto.Generador.CrearPedido(cliente, new[] { PesoKg }, new[] { Prioridad.Estandar });
            referencias[i] = new WeakReference(pedido);
            contexto.Registro.Registrar(pedido);
            contexto.Despacho.ProcesarRecepcion();
            new OperacionAsignarAVehiculo(contexto.Despacho, vehiculo, pedido).Ejecutar();
            Entregar(vehiculo, pedido);
        }

        return referencias;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference EntregarConHistorial(ContextoAplicacion contexto, Cliente cliente)
    {
        Pedido pedido = contexto.Generador.CrearPedido(cliente, new[] { PesoKg }, new[] { Prioridad.Estandar });
        contexto.Registro.Registrar(pedido);
        contexto.Despacho.ProcesarRecepcion();
        ResultadoAsignacion resultado = contexto.Asignacion.AsignarPendientes();
        Vehiculo vehiculo = Array.Find(contexto.Flota, v => v.Placa == resultado.Asignaciones[0].Placa)!;
        Entregar(vehiculo, pedido);
        return new WeakReference(pedido);
    }

    private static void Entregar(Vehiculo vehiculo, Pedido pedido)
    {
        pedido.CambiarEstado(EstadoPedido.EnRuta);
        pedido.CambiarEstado(EstadoPedido.Entregado);
        Assert.True(vehiculo.Descargar(pedido.Folio));
    }

    private static void RecolectarTodo()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }
}
