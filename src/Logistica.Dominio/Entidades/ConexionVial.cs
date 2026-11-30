using System.Globalization;

namespace Logistica.Dominio.Entidades;

/// <summary>Tramo vial entre dos nodos (arista del grafo de ruteo). Inmutable.</summary>
public sealed class ConexionVial
{
    /// <summary>Crea una conexion validando sus datos.</summary>
    /// <param name="codigoOrigen">Codigo del nodo de origen.</param>
    /// <param name="codigoDestino">Codigo del nodo de destino (distinto del origen).</param>
    /// <param name="distanciaKm">Distancia finita mayor que 0.</param>
    /// <param name="dobleSentido"><c>true</c> si se puede recorrer en ambos sentidos (genera dos aristas en el grafo).</param>
    /// <exception cref="ArgumentException">Si algun codigo es vacio o origen y destino son el mismo nodo.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Si la distancia no es positiva y finita.</exception>
    public ConexionVial(string codigoOrigen, string codigoDestino, double distanciaKm, bool dobleSentido)
    {
        CodigoOrigen = Validar.Texto(codigoOrigen, nameof(codigoOrigen));
        CodigoDestino = Validar.Texto(codigoDestino, nameof(codigoDestino));
        if (string.Equals(CodigoOrigen, CodigoDestino, StringComparison.Ordinal))
        {
            throw new ArgumentException($"Una conexion vial no puede empezar y terminar en el mismo nodo ({CodigoOrigen}).", nameof(codigoDestino));
        }

        DistanciaKm = Validar.Positivo(distanciaKm, nameof(distanciaKm));
        DobleSentido = dobleSentido;
    }

    /// <summary>Codigo del nodo de origen.</summary>
    public string CodigoOrigen { get; }

    /// <summary>Codigo del nodo de destino.</summary>
    public string CodigoDestino { get; }

    /// <summary>Distancia en km (peso de la arista).</summary>
    public double DistanciaKm { get; }

    /// <summary>Indica si la calle es de doble sentido.</summary>
    public bool DobleSentido { get; }

    /// <inheritdoc/>
    public override string ToString() =>
        $"{CodigoOrigen} {(DobleSentido ? "<->" : "->")} {CodigoDestino} ({DistanciaKm.ToString("0.##", CultureInfo.InvariantCulture)} km)";
}
