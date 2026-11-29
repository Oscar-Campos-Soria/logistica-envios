namespace Logistica.Estructuras.Excepciones;

/// <summary>Se intento leer o retirar un elemento de una estructura vacia.</summary>
public sealed class EstructuraVaciaException : EstructuraDatosException
{
    /// <summary>Mensaje usado cuando no se especifica otro.</summary>
    public const string MensajePorDefecto = "La estructura esta vacia; no hay elementos que leer o retirar.";

    /// <summary>Crea la excepcion con el mensaje por defecto.</summary>
    public EstructuraVaciaException()
        : base(MensajePorDefecto)
    {
    }

    /// <summary>Crea la excepcion con el mensaje indicado.</summary>
    /// <param name="mensaje">Descripcion del error en espanol.</param>
    public EstructuraVaciaException(string mensaje)
        : base(mensaje)
    {
    }

    /// <summary>Crea la excepcion con el mensaje y la causa indicados.</summary>
    /// <param name="mensaje">Descripcion del error en espanol.</param>
    /// <param name="causa">Excepcion que origino este error.</param>
    public EstructuraVaciaException(string mensaje, Exception causa)
        : base(mensaje, causa)
    {
    }
}
