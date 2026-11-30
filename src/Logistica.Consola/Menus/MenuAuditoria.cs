using System.Globalization;
using Logistica.Consola.EntradaSalida;
using Logistica.Servicios.Auditoria;

namespace Logistica.Consola.Menus;

/// <summary>Auditoria: deshacer, rehacer, bitacora y pilas.</summary>
public sealed class MenuAuditoria : MenuBase
{
    /// <summary>Registros de la bitacora que se muestran.</summary>
    public const int UltimosRegistros = 30;

    /// <summary>Crea el menu.</summary>
    /// <param name="contexto">Servicios.</param>
    /// <param name="consola">Consola.</param>
    /// <param name="lector">Lector.</param>
    public MenuAuditoria(ContextoAplicacion contexto, IConsola consola, LectorEntrada lector)
        : base(contexto, consola, lector)
    {
    }

    /// <inheritdoc/>
    public override string Titulo => "Auditoria (deshacer / rehacer)";

    /// <inheritdoc/>
    protected override (string Texto, Action Accion)[] Opciones() => new (string, Action)[]
    {
        ("Deshacer la ultima operacion", () => Consola.EscribirColor($"Deshecho: {Contexto.Auditoria.Deshacer().Descripcion}", ColorMensaje.Exito)),
        ("Rehacer", () => Consola.EscribirColor($"Rehecho: {Contexto.Auditoria.Rehacer().Descripcion}", ColorMensaje.Exito)),
        ("Ver la bitacora (ultimos 30 registros)", Bitacora),
        ("Ver la pila de deshacer (de la cima al fondo)", Pilas),
    };

    private void Bitacora()
    {
        RegistroAuditoria[] bitacora = Contexto.Auditoria.Bitacora();
        if (bitacora.Length == 0)
        {
            Consola.EscribirColor("La bitacora esta vacia.", ColorMensaje.Aviso);
            return;
        }

        for (int i = Math.Max(0, bitacora.Length - UltimosRegistros); i < bitacora.Length; i++)
        {
            RegistroAuditoria r = bitacora[i];
            Consola.EscribirLinea($"  #{r.Numero,4} {r.Fecha.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)} {r.Tipo,-9} {r.Descripcion}");
        }
    }

    private void Pilas()
    {
        string[] deshacer = Contexto.Auditoria.OperacionesParaDeshacer();
        Consola.EscribirColor($"Pila de deshacer ({deshacer.Length} de {Contexto.Auditoria.CapacidadHistorial}), cima primero:", ColorMensaje.Titulo);
        if (deshacer.Length == 0)
        {
            Consola.EscribirColor("  (vacia)", ColorMensaje.Aviso);
        }

        for (int i = 0; i < deshacer.Length; i++)
        {
            Consola.EscribirLinea($"  {(i == 0 ? "cima ->" : "       ")} {deshacer[i]}");
        }

        Consola.EscribirLinea($"Operaciones para rehacer: {Contexto.Auditoria.CantidadRehacer}");
    }
}
