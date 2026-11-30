using Logistica.Consola.EntradaSalida;
using Logistica.Dominio.Entidades;

namespace Logistica.Consola.Menus;

/// <summary>Flota de vehiculos y asignacion de carga best-fit.</summary>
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
    };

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
