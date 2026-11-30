namespace Logistica.Dominio.Entidades;

/// <summary>Cliente destinatario de los pedidos. Inmutable: todos los datos se validan en el constructor.</summary>
public sealed class Cliente
{
    /// <summary>Longitud maxima del nombre.</summary>
    public const int LongitudMaximaNombre = 100;

    /// <summary>Crea un cliente validando sus datos.</summary>
    /// <param name="id">Identificador mayor que 0.</param>
    /// <param name="nombre">Nombre no vacio de a lo mas 100 caracteres (se recortan espacios).</param>
    /// <param name="codigoPostal">Exactamente 5 digitos.</param>
    /// <param name="nodoDomicilio">Codigo del nodo del grafo donde se entrega (p. ej. "DOM-0007").</param>
    /// <exception cref="ArgumentOutOfRangeException">Si <paramref name="id"/> no es positivo.</exception>
    /// <exception cref="ArgumentException">Si algun texto es vacio, demasiado largo o mal formado.</exception>
    public Cliente(int id, string nombre, string codigoPostal, string nodoDomicilio)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);
        Id = id;
        Nombre = Validar.Texto(nombre, nameof(nombre), LongitudMaximaNombre);
        CodigoPostal = Validar.CodigoPostal(codigoPostal, nameof(codigoPostal));
        NodoDomicilio = Validar.Texto(nodoDomicilio, nameof(nodoDomicilio));
    }

    /// <summary>Identificador (mayor que 0).</summary>
    public int Id { get; }

    /// <summary>Nombre del cliente.</summary>
    public string Nombre { get; }

    /// <summary>Codigo postal de 5 digitos.</summary>
    public string CodigoPostal { get; }

    /// <summary>Codigo del nodo de la red (grafo) que corresponde a su domicilio.</summary>
    public string NodoDomicilio { get; }

    /// <inheritdoc/>
    public override string ToString() => $"Cliente {Id} ({Nombre}, CP {CodigoPostal})";
}
