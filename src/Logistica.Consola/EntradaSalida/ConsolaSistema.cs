namespace Logistica.Consola.EntradaSalida;

/// <summary>Implementacion de <see cref="IConsola"/> sobre <see cref="Console"/>.</summary>
public sealed class ConsolaSistema : IConsola
{
    /// <inheritdoc/>
    public void Escribir(string texto) => Console.Write(texto);

    /// <inheritdoc/>
    public void EscribirLinea(string texto = "") => Console.WriteLine(texto);

    /// <inheritdoc/>
    public void EscribirColor(string texto, ColorMensaje color)
    {
        ConsoleColor anterior = Console.ForegroundColor;
        Console.ForegroundColor = color switch
        {
            ColorMensaje.Exito => ConsoleColor.Green,
            ColorMensaje.Error => ConsoleColor.Red,
            ColorMensaje.Aviso => ConsoleColor.Yellow,
            ColorMensaje.Titulo => ConsoleColor.Cyan,
            _ => anterior,
        };
        Console.WriteLine(texto);
        Console.ForegroundColor = anterior;
    }

    /// <inheritdoc/>
    public string? LeerLinea() => Console.ReadLine();

    /// <inheritdoc/>
    public void Pausar()
    {
        Console.Write("Presiona Enter para continuar...");
        Console.ReadLine();
    }

    /// <inheritdoc/>
    public void Limpiar()
    {
        try
        {
            Console.Clear();
        }
        catch (IOException)
        {
            // La salida esta redirigida (archivo o tuberia): no hay pantalla que limpiar.
        }
    }
}
