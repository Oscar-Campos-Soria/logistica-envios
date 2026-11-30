using Logistica.Dominio.Enumeraciones;

namespace Logistica.Dominio.Entidades;

/// <summary>Nodo de la red de distribucion (vertice del grafo de ruteo). Inmutable.</summary>
public sealed class NodoDistribucion
{
    /// <summary>Crea un nodo validando sus datos.</summary>
    /// <param name="codigo">Codigo unico no vacio (p. ej. "ALM-01"); es la clave del vertice en el grafo.</param>
    /// <param name="nombre">Nombre descriptivo no vacio.</param>
    /// <param name="tipo">Tipo de nodo.</param>
    /// <param name="codigoPostal">Exactamente 5 digitos.</param>
    /// <exception cref="ArgumentException">Si algun texto es vacio o el codigo postal esta mal formado.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Si el tipo no esta definido.</exception>
    public NodoDistribucion(string codigo, string nombre, TipoNodo tipo, string codigoPostal)
    {
        Codigo = Validar.Texto(codigo, nameof(codigo));
        Nombre = Validar.Texto(nombre, nameof(nombre));
        Tipo = Validar.Enumeracion(tipo, nameof(tipo));
        CodigoPostal = Validar.CodigoPostal(codigoPostal, nameof(codigoPostal));
    }

    /// <summary>Codigo unico del nodo.</summary>
    public string Codigo { get; }

    /// <summary>Nombre descriptivo.</summary>
    public string Nombre { get; }

    /// <summary>Tipo de nodo.</summary>
    public TipoNodo Tipo { get; }

    /// <summary>Codigo postal.</summary>
    public string CodigoPostal { get; }

    /// <inheritdoc/>
    public override string ToString() => $"{Codigo} - {Nombre} ({Tipo})";
}
