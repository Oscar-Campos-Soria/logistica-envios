using System.Diagnostics.CodeAnalysis;
using Logistica.Consola.EntradaSalida;
using Logistica.Dominio.Entidades;
using Logistica.Dominio.Enumeraciones;

namespace Logistica.Consola.Menus;

/// <summary>Flota de vehiculos: asignacion de carga best-fit y reparto (salir a ruta, entregar, entrega fallida, regresar).</summary>
public sealed class MenuFlota : MenuBase
{
    /// <summary>Crea el menu.</summary>
    /// <param name="contexto">Servicios.</param>
    /// <param name="consola">Consola.</param>
    /// <param name="lector">Lector.</param>
    public MenuFlota(ContextoAplicacion contexto, IConsola consola, LectorEntrada lector)
        : base(contexto, consola, lector)
    {
    }

    /// <inheritdoc/>
    public override string Titulo => "Flota y carga";

    /// <inheritdoc/>
    protected override (string Texto, Action Accion)[] Opciones() => new (string, Action)[]
    {
        ("Ver flota (ocupacion)", () => Presentador.Flota(Consola, Contexto.Flota)),
        ("Asignar pedidos pendientes (best-fit en orden de prioridad)", Asignar),
        ("Ver la carga de un vehiculo", VerCarga),
        ("Iniciar ruta de un vehiculo (planifica su recorrido)", IniciarRuta),
        ("Confirmar la entrega de un pedido", ConfirmarEntrega),
        ("Registrar una entrega fallida (regresa al almacen)", RegistrarEntregaFallida),
        ("Finalizar la ruta de un vehiculo (regresa a su base)", FinalizarRuta),
    };

    private void IniciarRuta()
    {
        Vehiculo vehiculo = ElegirVehiculo();
        Consola.EscribirColor($"El vehiculo {vehiculo.Placa} sale a ruta.", ColorMensaje.Exito);
        Consola.EscribirLinea(Contexto.Reparto.IniciarRuta(vehiculo.Placa).FormatearRecorrido());
    }

    private void ConfirmarEntrega()
    {
        if (IntentarElegirPedidoEnRuta(out Pedido? pedido))
        {
            Consola.EscribirColor($"Entregado: {Presentador.Pedido(Contexto.Reparto.ConfirmarEntrega(pedido.Folio))}", ColorMensaje.Exito);
        }
    }

    private void RegistrarEntregaFallida()
    {
        if (IntentarElegirPedidoEnRuta(out Pedido? pedido))
        {
            string motivo = Lector.LeerTexto("Motivo", 100);
            Consola.EscribirColor($"Entrega fallida: {Presentador.Pedido(Contexto.Reparto.RegistrarEntregaFallida(pedido.Folio, motivo))}", ColorMensaje.Aviso);
            Consola.EscribirLinea("  Regresa al FRENTE de los despachados pendientes de carga: la siguiente asignacion lo sube a otro vehiculo en base.");
        }
    }

    private void FinalizarRuta()
    {
        Vehiculo vehiculo = ElegirVehiculo();
        Contexto.Reparto.FinalizarRuta(vehiculo.Placa);
        Consola.EscribirColor($"El vehiculo {vehiculo.Placa} regreso a su base {vehiculo.CodigoNodoBase}.", ColorMensaje.Exito);
    }

    private Vehiculo ElegirVehiculo()
    {
        Presentador.Flota(Consola, Contexto.Flota);
        return Contexto.Flota[Lector.LeerEntero("Vehiculo", 1, Contexto.Flota.Length) - 1];
    }

    /// <summary>Elige un vehiculo en ruta y uno de sus pedidos; avisa (sin pedir datos) si ninguno esta en ruta.</summary>
    private bool IntentarElegirPedidoEnRuta([NotNullWhen(true)] out Pedido? pedido)
    {
        pedido = null;
        if (Array.TrueForAll(Contexto.Flota, v => v.Estado != EstadoVehiculo.EnRuta))
        {
            Consola.EscribirColor("Ningun vehiculo esta en ruta.", ColorMensaje.Aviso);
            return false;
        }

        Vehiculo vehiculo = ElegirVehiculo();
        Pedido[] enRuta = Contexto.Reparto.PedidosEnRuta(vehiculo.Placa);
        if (enRuta.Length == 0)
        {
            Consola.EscribirColor($"El vehiculo {vehiculo.Placa} no lleva pedidos en ruta.", ColorMensaje.Aviso);
            return false;
        }

        for (int i = 0; i < enRuta.Length; i++)
        {
            Consola.EscribirLinea($"  {i + 1}) {Presentador.Pedido(enRuta[i])}");
        }

        pedido = enRuta[Lector.LeerEntero("Pedido", 1, enRuta.Length) - 1];
        return true;
    }

    private void Asignar()
    {
        Presentador.ResultadoAsignacion(Consola, Contexto.Asignacion.AsignarPendientes());
        Presentador.Flota(Consola, Contexto.Flota);
    }

    private void VerCarga()
    {
        Presentador.Flota(Consola, Contexto.Flota);
        Vehiculo vehiculo = Contexto.Flota[Lector.LeerEntero("Vehiculo", 1, Contexto.Flota.Length) - 1];
        Pedido[] pedidos = vehiculo.Pedidos();
        Consola.EscribirColor($"{vehiculo}", ColorMensaje.Titulo);
        if (pedidos.Length == 0)
        {
            Consola.EscribirColor("  (sin carga)", ColorMensaje.Aviso);
        }

        foreach (Pedido pedido in pedidos)
        {
            Consola.EscribirLinea($"  {Presentador.Pedido(pedido)}");
        }
    }
}
