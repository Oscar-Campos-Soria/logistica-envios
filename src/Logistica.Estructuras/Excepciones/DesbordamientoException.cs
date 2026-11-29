namespace Logistica.Estructuras.Excepciones;

/// <summary>Se intento agregar un elemento a una estructura que ya alcanzo su capacidad maxima.</summary>
public sealed class DesbordamientoException : EstructuraDatosException
{
    /// <summary>Mensaje usado cuando no se especifica otro.</summary>
    public const string MensajePorDefecto = "La estructura alcanzo su capacidad maxima; no se pueden agregar mas elementos.";

    /// <summary>Crea la excepcion con el mensaje por defecto.</summary>
    public DesbordamientoException()
        : base(MensajePorDefecto)
    {
    }

    /// <summary>Crea la excepcion con el mensaje indicado.</summary>
    /// <param name="mensaje">Descripcion del error en espanol.</param>
    public DesbordamientoException(string mensaje)
        : base(mensaje)
    {
    }

    /// <summary>Crea la excepcion con el mensaje y la causa indicados.</summary>
    /// <param name="mensaje">Descripcion del error en espanol.</param>
    /// <param name="causa">Excepcion que origino este error.</param>
    public DesbordamientoException(string mensaje, Exception causa)
        : base(mensaje, causa)
    {
    }
}
