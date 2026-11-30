namespace Logistica.Dominio.Excepciones;

/// <summary>Se violo una regla de negocio (p. ej. la carga excede la capacidad del vehiculo).</summary>
public sealed class ReglaDeNegocioException : DominioException
{
    /// <summary>Crea la excepcion con el mensaje indicado.</summary>
    /// <param name="mensaje">Descripcion de la regla violada.</param>
    public ReglaDeNegocioException(string mensaje)
        : base(mensaje)
    {
    }

    /// <summary>Crea la excepcion con el mensaje y la causa indicados.</summary>
    /// <param name="mensaje">Descripcion de la regla violada.</param>
    /// <param name="causa">Excepcion que origino este error.</param>
    public ReglaDeNegocioException(string mensaje, Exception causa)
        : base(mensaje, causa)
    {
    }
}
