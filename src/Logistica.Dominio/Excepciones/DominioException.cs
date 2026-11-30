namespace Logistica.Dominio.Excepciones;

/// <summary>
/// Base de las excepciones del dominio logistico. Hereda de <see cref="InvalidOperationException"/>: senala una
/// operacion que no es valida para el estado actual de una entidad. Los datos de entrada invalidos (peso negativo,
/// codigo postal mal formado) usan las excepciones de argumento de .NET.
/// </summary>
public abstract class DominioException : InvalidOperationException
{
    /// <summary>Crea la excepcion con el mensaje indicado.</summary>
    /// <param name="mensaje">Descripcion del error en espanol.</param>
    protected DominioException(string mensaje)
        : base(mensaje)
    {
    }

    /// <summary>Crea la excepcion con el mensaje y la causa indicados.</summary>
    /// <param name="mensaje">Descripcion del error en espanol.</param>
    /// <param name="causa">Excepcion que origino este error.</param>
    protected DominioException(string mensaje, Exception causa)
        : base(mensaje, causa)
    {
    }
}
