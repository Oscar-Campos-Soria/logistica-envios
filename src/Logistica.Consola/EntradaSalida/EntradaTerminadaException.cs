namespace Logistica.Consola.EntradaSalida;

/// <summary>
/// La entrada estandar se acabo (fin de archivo, Ctrl+D o una tuberia vacia). Hereda de <see cref="Exception"/> y no de
/// <see cref="InvalidOperationException"/> a proposito: los menus atrapan los errores de dominio y de estructuras, pero
/// esta excepcion debe atravesarlos para que la aplicacion termine limpia.
/// </summary>
public sealed class EntradaTerminadaException : Exception
{
    /// <summary>Crea la excepcion con el mensaje por defecto.</summary>
    public EntradaTerminadaException()
        : base("La entrada estandar termino.")
    {
    }

    /// <summary>Crea la excepcion con el mensaje indicado.</summary>
    /// <param name="mensaje">Mensaje.</param>
    public EntradaTerminadaException(string mensaje)
        : base(mensaje)
    {
    }

    /// <summary>Crea la excepcion con mensaje y causa.</summary>
    /// <param name="mensaje">Mensaje.</param>
    /// <param name="causa">Causa.</param>
    public EntradaTerminadaException(string mensaje, Exception causa)
        : base(mensaje, causa)
    {
    }
}
