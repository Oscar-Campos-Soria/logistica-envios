namespace Logistica.Estructuras.Excepciones;

/// <summary>No existe camino entre el origen y el destino pedidos (el destino es inalcanzable en el grafo).</summary>
public sealed class CaminoInexistenteException : EstructuraDatosException
{
    /// <summary>Mensaje usado cuando no se especifica otro.</summary>
    public const string MensajePorDefecto = "No existe un camino desde el origen hasta el destino.";

    /// <summary>Crea la excepcion con el mensaje por defecto.</summary>
    public CaminoInexistenteException()
        : base(MensajePorDefecto)
    {
    }

    /// <summary>Crea la excepcion con el mensaje indicado.</summary>
    /// <param name="mensaje">Descripcion del error en espanol.</param>
    public CaminoInexistenteException(string mensaje)
        : base(mensaje)
    {
    }

    /// <summary>Crea la excepcion con el mensaje y la causa indicados.</summary>
    /// <param name="mensaje">Descripcion del error en espanol.</param>
    /// <param name="causa">Excepcion que origino este error.</param>
    public CaminoInexistenteException(string mensaje, Exception causa)
        : base(mensaje, causa)
    {
    }
}
