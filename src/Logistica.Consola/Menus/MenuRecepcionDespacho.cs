using Logistica.Consola.EntradaSalida;
using Logistica.Dominio.Entidades;
using Logistica.Dominio.Enumeraciones;
using Logistica.Estructuras.Excepciones;
using Logistica.Servicios.Auditoria;

namespace Logistica.Consola.Menus;

/// <summary>Recepcion (buffer FIFO) y despacho priorizado (cola de prioridad).</summary>
public sealed class MenuRecepcionDespacho : MenuBase
{
    /// <summary>Crea el menu.</summary>
    /// <param name="contexto">Servicios.</param>
    /// <param name="consola">Consola.</param>
    /// <param name="lector">Lector.</param>
    public MenuRecepcionDespacho(ContextoAplicacion contexto, IConsola consola, LectorEntrada lector)
        : base(contexto, consola, lector)
    {
    }

    /// <inheritdoc/>
    public override string Titulo => "Recepcion y despacho";

    /// <inheritdoc/>
    protected override (string Texto, Action Accion)[] Opciones() => new (string, Action)[]
    {
        ("Registrar pedido manual", RegistrarManual),
        ("Generar N pedidos aleatorios", GenerarAleatorios),
        ("Procesar recepcion (buffer -> cola de prioridad)", Procesar),
        ("Ver siguiente a despachar", VerSiguiente),
        ("Despachar siguiente", Despachar),
        ("Cancelar pedido por folio", Cancelar),
        ("Ver estado del despacho", () => Presentador.EstadoDespacho(Consola, Contexto)),
    };

    private void RegistrarManual()
    {
        Cliente[] clientes = Contexto.Clientes.Todos();
        Consola.EscribirLinea($"Clientes disponibles: {clientes[0].Id} a {clientes[^1].Id} (p. ej. {clientes[0]}).");
        Cliente cliente = Contexto.Clientes.Obtener(Lector.LeerEntero("Id del cliente", 1, int.MaxValue));
        int cantidad = Lector.LeerEntero("Numero de paquetes", 1, 5);
        var pesos = new double[cantidad];
        var prioridades = new Prioridad[cantidad];
        for (int i = 0; i < cantidad; i++)
        {
            pesos[i] = Lector.LeerDecimal($"Peso del paquete {i + 1} en kg", 0.01, Paquete.PesoMaximoKg);
            prioridades[i] = Lector.LeerEnum<Prioridad>($"Prioridad del paquete {i + 1}:");
        }

        Pedido pedido = Contexto.Generador.CrearPedido(cliente, pesos, prioridades);
        Contexto.Registro.Registrar(pedido);
        Consola.EscribirColor($"Registrado en el buffer: {Presentador.Pedido(pedido)}", ColorMensaje.Exito);
    }

    private void GenerarAleatorios()
    {
        int n = Lector.LeerEntero("Cuantos pedidos", 1, 1000);
        Pedido[] pedidos = Contexto.Generador.GenerarPedidos(n, Contexto.Clientes.Todos());
        int registrados = 0;
        try
        {
            foreach (Pedido pedido in pedidos)
            {
                Contexto.Registro.Registrar(pedido);
                registrados++;
            }
        }
        catch (DesbordamientoException ex)
        {
            MostrarError(ex);
            Consola.EscribirColor($"El buffer estatico se lleno: se registraron {registrados} de {n} (contrapresion).", ColorMensaje.Aviso);
            return;
        }

        Consola.EscribirColor($"{registrados} pedido(s) registrados en el buffer.", ColorMensaje.Exito);
    }

    private void Procesar()
    {
        int procesados = Contexto.Despacho.ProcesarRecepcion();
        Consola.EscribirColor($"{procesados} pedido(s) procesados: pasaron del buffer a la cola de prioridad.", ColorMensaje.Exito);
    }

    private void VerSiguiente() => Consola.EscribirLinea($"Siguiente: {Presentador.Pedido(Contexto.Despacho.VerSiguiente())}");

    private void Despachar()
    {
        var operacion = new OperacionDespachar(Contexto.Despacho);
        Contexto.Auditoria.Ejecutar(operacion);
        Consola.EscribirColor($"Despachado: {Presentador.Pedido(operacion.PedidoDespachado!)}", ColorMensaje.Exito);
    }

    private void Cancelar()
    {
        long folio = Lector.LeerEntero("Folio a cancelar", 1, int.MaxValue);
        Contexto.Auditoria.Ejecutar(new OperacionCancelarPedido(Contexto.Despacho, folio));
        Consola.EscribirColor($"Pedido {folio} cancelado (se puede deshacer desde Auditoria).", ColorMensaje.Exito);
    }
}
