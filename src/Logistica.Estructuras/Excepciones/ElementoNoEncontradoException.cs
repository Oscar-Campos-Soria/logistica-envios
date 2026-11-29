namespace Logistica.Estructuras.Excepciones;

/// <summary>Ningun elemento de la estructura cumple el criterio de busqueda.</summary>
public sealed class ElementoNoEncontradoException : EstructuraDatosException
{
    /// <summary>Mensaje usado cuando no se especifica otro.</summary>
    public const string MensajePorDefecto = "Ningun elemento de la estructura cumple el criterio de busqueda.";

    /// <summary>Crea la excepcion con el mensaje por defecto.</summary>
    public ElementoNoEncontradoException()
        : base(MensajePorDefecto)
    {
    }

    /// <summary>Crea la excepcion con el mensaje indicado.</summary>
    /// <param name="mensaje">Descripcion del error en espanol.</param>
    public ElementoNoEncontradoException(string mensaje)
        : base(mensaje)
    {
    }

    /// <summary>Crea la excepcion con el mensaje y la causa indicados.</summary>
    /// <param name="mensaje">Descripcion del error en espanol.</param>
    /// <param name="causa">Excepcion que origino este error.</param>
    public ElementoNoEncontradoException(string mensaje, Exception causa)
        : base(mensaje, causa)
    {
    }
}
