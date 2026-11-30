namespace Logistica.Consola.Menus;

/// <summary>Un menu de la aplicacion.</summary>
public interface IMenu
{
    /// <summary>Titulo que aparece en el menu principal.</summary>
    string Titulo { get; }

    /// <summary>Muestra el menu y atiende al usuario hasta que elige volver.</summary>
    void Ejecutar();
}
