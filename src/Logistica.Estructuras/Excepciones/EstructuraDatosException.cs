namespace Logistica.Estructuras.Excepciones;

/// <summary>
/// Base de todas las excepciones propias de las estructuras de datos del proyecto.
/// Hereda de <see cref="InvalidOperationException"/> porque todas senalan una operacion
/// que no es valida para el estado actual de la estructura.
/// </summary>
public abstract class EstructuraDatosException : InvalidOperationException
{
    /// <summary>Crea la excepcion con el mensaje indicado.</summary>
    /// <param name="mensaje">Descripcion del error en espanol.</param>
    protected EstructuraDatosException(string mensaje)
        : base(mensaje)
    {
    }

    /// <summary>Crea la excepcion con el mensaje y la causa indicados.</summary>
    /// <param name="mensaje">Descripcion del error en espanol.</param>
    /// <param name="causa">Excepcion que origino este error.</param>
    protected EstructuraDatosException(string mensaje, Exception causa)
        : base(mensaje, causa)
    {
    }
}
