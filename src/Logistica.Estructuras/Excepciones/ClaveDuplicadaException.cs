namespace Logistica.Estructuras.Excepciones;

/// <summary>Se intento agregar una clave que ya existe en la estructura.</summary>
public sealed class ClaveDuplicadaException : EstructuraDatosException
{
    /// <summary>Mensaje usado cuando no se especifica otro.</summary>
    public const string MensajePorDefecto = "La clave ya existe en la estructura.";

    /// <summary>Crea la excepcion con el mensaje por defecto.</summary>
    public ClaveDuplicadaException()
        : base(MensajePorDefecto)
    {
    }

    /// <summary>Crea la excepcion con el mensaje indicado.</summary>
    /// <param name="mensaje">Descripcion del error en espanol.</param>
    public ClaveDuplicadaException(string mensaje)
        : base(mensaje)
    {
    }

    /// <summary>Crea la excepcion con el mensaje y la causa indicados.</summary>
    /// <param name="mensaje">Descripcion del error en espanol.</param>
    /// <param name="causa">Excepcion que origino este error.</param>
    public ClaveDuplicadaException(string mensaje, Exception causa)
        : base(mensaje, causa)
    {
    }
}
