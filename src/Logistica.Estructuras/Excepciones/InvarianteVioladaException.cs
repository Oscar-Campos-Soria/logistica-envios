namespace Logistica.Estructuras.Excepciones;

/// <summary>La validacion interna detecto que la estructura no cumple sus invariantes (uso exclusivo de diagnostico y pruebas).</summary>
public sealed class InvarianteVioladaException : EstructuraDatosException
{
    /// <summary>Mensaje usado cuando no se especifica otro.</summary>
    public const string MensajePorDefecto = "La estructura no cumple sus invariantes internos.";

    /// <summary>Crea la excepcion con el mensaje por defecto.</summary>
    public InvarianteVioladaException()
        : base(MensajePorDefecto)
    {
    }

    /// <summary>Crea la excepcion con el mensaje indicado.</summary>
    /// <param name="mensaje">Descripcion del error en espanol.</param>
    public InvarianteVioladaException(string mensaje)
        : base(mensaje)
    {
    }

    /// <summary>Crea la excepcion con el mensaje y la causa indicados.</summary>
    /// <param name="mensaje">Descripcion del error en espanol.</param>
    /// <param name="causa">Excepcion que origino este error.</param>
    public InvarianteVioladaException(string mensaje, Exception causa)
        : base(mensaje, causa)
    {
    }
}
