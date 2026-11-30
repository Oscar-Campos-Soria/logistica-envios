using Logistica.Consola.Demo;
using Logistica.Consola.EntradaSalida;
using Logistica.Consola.Menus;
using Logistica.Servicios.Comun;

namespace Logistica.Consola.Arranque;

/// <summary>Arranque de la aplicacion: interpreta los argumentos y abre la demostracion o el menu interactivo.</summary>
public static class Aplicacion
{
    /// <summary>Codigo de salida normal.</summary>
    public const int SalidaCorrecta = 0;

    /// <summary>Codigo de salida por argumentos invalidos.</summary>
    public const int SalidaArgumentosInvalidos = 2;

    /// <summary>Ejecuta la aplicacion.</summary>
    /// <param name="args">Argumentos de la linea de comandos.</param>
    /// <param name="consola">Consola (real o falsa en pruebas).</param>
    /// <param name="reloj">Reloj; si es <c>null</c>, el del sistema.</param>
    /// <returns>Codigo de salida del proceso.</returns>
    public static int Ejecutar(string[] args, IConsola consola, IReloj? reloj = null)
    {
        ArgumentNullException.ThrowIfNull(consola);
        if (!OpcionesArranque.IntentarLeer(args, out OpcionesArranque opciones, out string error))
        {
            consola.EscribirColor(error, ColorMensaje.Error);
            consola.EscribirLinea(OpcionesArranque.Uso);
            return SalidaArgumentosInvalidos;
        }

        var lector = new LectorEntrada(consola);
        try
        {
            if (opciones.Demo)
            {
                var contextoDemo = new ContextoAplicacion(TipoBuffer.Estatico, opciones.Semilla, reloj);
                new GuionDemostracion(contextoDemo, consola, pausar: !opciones.SinPausa).Ejecutar();
                return SalidaCorrecta;
            }

            consola.EscribirColor("Logistica de envios - Estructuras de Datos (TecNM)", ColorMensaje.Titulo);
            TipoBuffer tipo = lector.LeerEntero("Buffer de recepcion: 1 = estatico (50, con tope), 2 = dinamico (sin tope)", 1, 2) == 1
                ? TipoBuffer.Estatico
                : TipoBuffer.Dinamico;
            var contexto = new ContextoAplicacion(tipo, opciones.Semilla, reloj);
            consola.EscribirColor($"Buffer {contexto.DescripcionBuffer}; {contexto.Clientes.Contar} clientes de ejemplo; red de {contexto.Red.CantidadNodos} nodos.", ColorMensaje.Exito);
            CrearMenuPrincipal(contexto, consola, lector).Ejecutar();
            consola.EscribirLinea("Hasta luego.");
        }
        catch (EntradaTerminadaException)
        {
            consola.EscribirColor("Fin de la entrada: la aplicacion termina.", ColorMensaje.Aviso);
        }

        return SalidaCorrecta;
    }

    /// <summary>Arma el menu principal con todos los submenus.</summary>
    /// <param name="contexto">Servicios.</param>
    /// <param name="consola">Consola.</param>
    /// <param name="lector">Lector.</param>
    /// <returns>El menu principal.</returns>
    public static MenuPrincipal CrearMenuPrincipal(ContextoAplicacion contexto, IConsola consola, LectorEntrada lector) => new(
        consola,
        lector,
        new IMenu[]
        {
            new MenuRecepcionDespacho(contexto, consola, lector),
            new MenuCatalogo(contexto, consola, lector),
            new MenuFlota(contexto, consola, lector),
            new MenuRutas(contexto, consola, lector),
            new MenuLotes(contexto, consola, lector),
            new MenuAuditoria(contexto, consola, lector),
            new MenuCasosBorde(contexto, consola, lector),
        });
}
