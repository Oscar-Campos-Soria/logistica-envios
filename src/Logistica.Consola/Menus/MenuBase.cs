using Logistica.Consola.EntradaSalida;

namespace Logistica.Consola.Menus;

/// <summary>
/// Base de los submenus: muestra las opciones, ejecuta la elegida y ATRAPA los errores de dominio y de estructuras
/// (<see cref="InvalidOperationException"/>, base de ambas jerarquias) y de argumentos, mostrandolos en rojo. Asi una
/// operacion invalida nunca tumba la aplicacion. <see cref="EntradaTerminadaException"/> no se atrapa: deja salir.
/// </summary>
public abstract class MenuBase : IMenu
{
    /// <summary>Inicializa el menu.</summary>
    /// <param name="contexto">Servicios.</param>
    /// <param name="consola">Consola.</param>
    /// <param name="lector">Lector validado.</param>
    protected MenuBase(ContextoAplicacion contexto, IConsola consola, LectorEntrada lector)
    {
        Contexto = contexto ?? throw new ArgumentNullException(nameof(contexto));
        Consola = consola ?? throw new ArgumentNullException(nameof(consola));
        Lector = lector ?? throw new ArgumentNullException(nameof(lector));
    }

    /// <inheritdoc/>
    public abstract string Titulo { get; }

    /// <summary>Servicios de la aplicacion.</summary>
    protected ContextoAplicacion Contexto { get; }

    /// <summary>Consola.</summary>
    protected IConsola Consola { get; }

    /// <summary>Lector validado.</summary>
    protected LectorEntrada Lector { get; }

    /// <inheritdoc/>
    public void Ejecutar()
    {
        (string Texto, Action Accion)[] opciones = Opciones();
        var textos = new string[opciones.Length];
        for (int i = 0; i < opciones.Length; i++)
        {
            textos[i] = opciones[i].Texto;
        }

        while (true)
        {
            Consola.EscribirLinea();
            Consola.EscribirColor($"=== {Titulo} ===", ColorMensaje.Titulo);
            int opcion = Lector.LeerOpcion(textos, "Volver al menu principal");
            if (opcion == 0)
            {
                return;
            }

            Proteger(opciones[opcion - 1].Accion);
        }
    }

    /// <summary>Ejecuta una accion mostrando en rojo los errores de dominio, de estructuras y de argumentos.</summary>
    /// <param name="accion">Accion a ejecutar.</param>
    protected void Proteger(Action accion)
    {
        try
        {
            accion();
        }
        catch (InvalidOperationException ex)
        {
            MostrarError(ex);
        }
        catch (ArgumentException ex)
        {
            MostrarError(ex);
        }
    }

    /// <summary>Muestra una excepcion controlada en rojo.</summary>
    /// <param name="ex">Excepcion.</param>
    protected void MostrarError(Exception ex) => Consola.EscribirColor($"[{ex.GetType().Name}] {ex.Message}", ColorMensaje.Error);

    /// <summary>Opciones del menu (texto y accion), en el orden en que se muestran.</summary>
    /// <returns>Arreglo de opciones.</returns>
    protected abstract (string Texto, Action Accion)[] Opciones();
}
