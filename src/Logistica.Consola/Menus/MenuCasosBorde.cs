using Logistica.Consola.EntradaSalida;
using Logistica.Dominio.Entidades;
using Logistica.Dominio.Enumeraciones;
using Logistica.Servicios.AsignacionCarga;
using Logistica.Servicios.Auditoria;
using Logistica.Servicios.Despacho;
using Logistica.Servicios.Reparto;
using Logistica.Servicios.Ruteo;

namespace Logistica.Consola.Menus;

/// <summary>
/// Casos de borde para la demostracion. Cada uno provoca a proposito la excepcion controlada, la muestra y dice que
/// estructura la produjo. Los que necesitan un estado especial usan servicios TEMPORALES para no alterar los datos
/// del usuario.
/// </summary>
public sealed class MenuCasosBorde : MenuBase
{
    /// <summary>Capacidad del buffer temporal que se llena a proposito.</summary>
    public const int CapacidadBufferDemo = 5;

    /// <summary>Crea el menu.</summary>
    /// <param name="contexto">Servicios.</param>
    /// <param name="consola">Consola.</param>
    /// <param name="lector">Lector.</param>
    public MenuCasosBorde(ContextoAplicacion contexto, IConsola consola, LectorEntrada lector)
        : base(contexto, consola, lector)
    {
    }

    /// <inheritdoc/>
    public override string Titulo => "Casos de borde";

    /// <summary>Ejecuta todos los casos en orden (lo usa tambien la demostracion).</summary>
    public void EjecutarTodos()
    {
        RutaInalcanzable();
        DeshacerVacio();
        DespacharColaVacia();
        DesbordarBuffer();
        GuiaInexistente();
        PedidoDemasiadoPesado();
        EntregarSinEstarEnRuta();
        CargarVehiculoEnRuta();
    }

    /// <inheritdoc/>
    protected override (string Texto, Action Accion)[] Opciones() => new (string, Action)[]
    {
        ("Ruta hacia DOM-12 (inalcanzable)", RutaInalcanzable),
        ("Deshacer con la pila vacia", DeshacerVacio),
        ("Despachar con la cola vacia", DespacharColaVacia),
        ("Llenar el buffer estatico hasta desbordarlo", DesbordarBuffer),
        ("Buscar una guia inexistente", GuiaInexistente),
        ("Pedido mas pesado que todos los vehiculos", PedidoDemasiadoPesado),
        ("Confirmar la entrega de un pedido que no esta EnRuta", EntregarSinEstarEnRuta),
        ("Cargar un vehiculo que esta EnRuta", CargarVehiculoEnRuta),
        ("Ejecutar todos", EjecutarTodos),
    };

    private void RutaInalcanzable() => Caso(
        "Ruta ALM-01 -> DOM-12",
        "Grafo dirigido + Dijkstra: DOM-12 no tiene ninguna arista de entrada, su distancia queda en infinito.",
        () => Contexto.Ruteo.CalcularRuta("ALM-01", RedEjemplo.DomicilioInaccesible));

    private void DeshacerVacio() => Caso(
        "Deshacer sin operaciones",
        "Pila (nodos enlazados) de la auditoria vacia: Desapilar no tiene cima.",
        () => new ServicioAuditoria(Contexto.Reloj).Deshacer());

    private void DespacharColaVacia() => Caso(
        "Despachar con la cola vacia",
        "Cola de prioridad (monticulo binario) vacia: no hay raiz que extraer.",
        () => new ServicioDespacho(new BufferRecepcionDinamico<Pedido>(), Contexto.Reloj).DespacharSiguiente());

    private void DesbordarBuffer()
    {
        var despacho = new ServicioDespacho(new BufferRecepcionEstatico<Pedido>(CapacidadBufferDemo), Contexto.Reloj);
        Pedido[] pedidos = Contexto.Generador.GenerarPedidos(CapacidadBufferDemo + 1, Contexto.Clientes.Todos());
        Caso(
            $"Recibir {CapacidadBufferDemo + 1} pedidos en un buffer estatico de capacidad {CapacidadBufferDemo}",
            "ColaCircular de arreglo fijo llena: rechaza el elemento (contrapresion) en lugar de crecer.",
            () =>
            {
                foreach (Pedido pedido in pedidos)
                {
                    despacho.RecibirPedido(pedido);
                    Consola.EscribirLinea($"  recibido {pedido.Folio} -> en buffer: {despacho.PendientesEnBuffer}/{CapacidadBufferDemo}");
                }
            });
    }

    private void GuiaInexistente() => Caso(
        "Buscar la guia GUIA-9999999999",
        "TablaHash (encadenamiento separado): la cadena de su cubeta no contiene la clave.",
        () => Contexto.Catalogo.ObtenerPorGuia("GUIA-9999999999"));

    private void PedidoDemasiadoPesado()
    {
        Cliente cliente = Contexto.Clientes.Todos()[0];
        Pedido pesado = Contexto.Generador.CrearPedido(cliente, new[] { 400.0 }, new[] { Prioridad.Express });
        var vehiculo = new Vehiculo("VAN-DEMO", 150, "ALM-01");
        Caso(
            "Cargar un pedido de 400 kg en una camioneta de 150 kg",
            "Vehiculo (ArregloDinamico de carga): la regla de capacidad rechaza la carga.",
            () => vehiculo.Cargar(pesado));

        // Con la asignacion automatica no hay excepcion: la regla 2 lo rechaza (cancelandolo) y sigue.
        var despacho = new ServicioDespacho(new BufferRecepcionDinamico<Pedido>(), Contexto.Reloj);
        despacho.RecibirPedido(pesado);
        despacho.ProcesarRecepcion();
        var asignacion = new ServicioAsignacionCarga(despacho, new[] { vehiculo }, new ServicioAuditoria(Contexto.Reloj));
        Consola.EscribirLinea("  Con la asignacion automatica (regla 2: nunca cabra -> se rechaza y se continua):");
        Presentador.ResultadoAsignacion(Consola, asignacion.AsignarPendientes());
    }

    private void EntregarSinEstarEnRuta()
    {
        // Escenario propio: un vehiculo EN BASE con un pedido AsignadoAVehiculo (la ruta todavia no inicia).
        var despacho = new ServicioDespacho(new BufferRecepcionDinamico<Pedido>(), Contexto.Reloj);
        var auditoria = new ServicioAuditoria(Contexto.Reloj);
        var vehiculo = new Vehiculo("VAN-DEMO", 150, "ALM-01");
        Pedido pedido = Contexto.Generador.CrearPedido(Contexto.Clientes.Todos()[0], new[] { 10.0 }, new[] { Prioridad.Estandar });
        despacho.RecibirPedido(pedido);
        despacho.ProcesarRecepcion();
        new ServicioAsignacionCarga(despacho, new[] { vehiculo }, auditoria).AsignarPendientes();
        var reparto = new ServicioReparto(despacho, Contexto.Ruteo, auditoria, new[] { vehiculo });
        Caso(
            $"Confirmar la entrega del pedido {pedido.Folio} ({pedido.Estado}, vehiculo en base)",
            "Maquina de estados (matriz de adyacencia): AsignadoAVehiculo -> Entregado no es una transicion; primero hay que iniciar la ruta.",
            () => reparto.ConfirmarEntrega(pedido.Folio));
    }

    private void CargarVehiculoEnRuta()
    {
        var vehiculo = new Vehiculo("VAN-DEMO", 150, "ALM-01");
        vehiculo.IniciarRuta();
        Pedido pedido = Contexto.Generador.CrearPedido(Contexto.Clientes.Todos()[0], new[] { 10.0 }, new[] { Prioridad.Estandar });
        Caso(
            "Cargar un pedido en un vehiculo que ya salio a ruta",
            "Vehiculo (EstadoVehiculo.EnRuta): no acepta carga hasta regresar a su base; la asignacion best-fit lo ignora.",
            () => vehiculo.Cargar(pedido));
    }

    private void Caso(string titulo, string estructura, Action accion)
    {
        Consola.EscribirColor($"> Caso: {titulo}", ColorMensaje.Titulo);
        try
        {
            accion();
            Consola.EscribirColor("  (no se produjo ninguna excepcion)", ColorMensaje.Aviso);
        }
        catch (InvalidOperationException ex)
        {
            Consola.EscribirColor($"  Excepcion controlada [{ex.GetType().Name}]: {ex.Message}", ColorMensaje.Error);
            Consola.EscribirLinea($"  Estructura: {estructura}");
        }
    }
}
