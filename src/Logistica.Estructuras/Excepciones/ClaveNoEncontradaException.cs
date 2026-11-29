namespace Logistica.Estructuras.Excepciones;

/// <summary>Se busco una clave que no existe en la estructura.</summary>
public sealed class ClaveNoEncontradaException : EstructuraDatosException
{
    /// <summary>Mensaje usado cuando no se especifica otro.</summary>
    public const string MensajePorDefecto = "La clave no existe en la estructura.";

    /// <summary>Crea la excepcion con el mensaje por defecto.</summary>
    public ClaveNoEncontradaException()
        : base(MensajePorDefecto)
    {
    }

    /// <summary>Crea la excepcion con el mensaje indicado.</summary>
    /// <param name="mensaje">Descripcion del error en espanol.</param>
    public ClaveNoEncontradaException(string mensaje)
        : base(mensaje)
    {
    }

    /// <summary>Crea la excepcion con el mensaje y la causa indicados.</summary>
    /// <param name="mensaje">Descripcion del error en espanol.</param>
    /// <param name="causa">Excepcion que origino este error.</param>
    public ClaveNoEncontradaException(string mensaje, Exception causa)
        : base(mensaje, causa)
    {
    }
}
