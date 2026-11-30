using Logistica.Consola.EntradaSalida;

namespace Logistica.Consola.Menus;

/// <summary>Menu principal: lista los submenus recibidos. Ultima red de seguridad ante errores inesperados.</summary>
public sealed class MenuPrincipal : IMenu
{
    private readonly IConsola _consola;
    private readonly LectorEntrada _lector;
    private readonly IMenu[] _menus;

    /// <summary>Crea el menu principal.</summary>
    /// <param name="consola">Consola.</param>
    /// <param name="lector">Lector.</param>
    /// <param name="menus">Submenus, en el orden en que se muestran. El arreglo se copia.</param>
    public MenuPrincipal(IConsola consola, LectorEntrada lector, IMenu[] menus)
    {
        _consola = consola ?? throw new ArgumentNullException(nameof(consola));
        _lector = lector ?? throw new ArgumentNullException(nameof(lector));
        ArgumentNullException.ThrowIfNull(menus);
        _menus = (IMenu[])menus.Clone();
    }

    /// <inheritdoc/>
    public string Titulo => "Logistica de envios - menu principal";

    /// <inheritdoc/>
    public void Ejecutar()
    {
        var titulos = new string[_menus.Length];
        for (int i = 0; i < _menus.Length; i++)
        {
            titulos[i] = _menus[i].Titulo;
        }

        while (true)
        {
            _consola.EscribirLinea();
            _consola.EscribirColor($"##### {Titulo} #####", ColorMensaje.Titulo);
            int opcion = _lector.LeerOpcion(titulos, "Salir");
            if (opcion == 0)
            {
                return;
            }

            try
            {
                _menus[opcion - 1].Ejecutar();
            }
            catch (Exception ex) when (ex is not EntradaTerminadaException)
            {
                // Los submenus ya atrapan los errores esperados; esto solo atrapa defectos inesperados.
                _consola.EscribirColor($"Error inesperado ({ex.GetType().Name}): {ex.Message}", ColorMensaje.Error);
            }
        }
    }
}
