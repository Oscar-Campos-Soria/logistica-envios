using System.Text;
using Logistica.Dominio.Entidades;

namespace Logistica.Servicios.Ruteo;

/// <summary>
/// Recorrido de un vehiculo con varias paradas: sale de la base, visita las paradas en el orden elegido por la
/// heuristica y regresa a la base. Inmutable: los arreglos se entregan como copia.
/// </summary>
public sealed class RecorridoVehiculo
{
    private readonly NodoDistribucion[] _paradas;
    private readonly TramoEntrega[] _tramos;
    private readonly string[] _inalcanzables;

    internal RecorridoVehiculo(NodoDistribucion basePartida, NodoDistribucion[] paradas, TramoEntrega[] tramos, string[] inalcanzables, bool regresaABase)
    {
        Base = basePartida;
        _paradas = paradas;
        _tramos = tramos;
        _inalcanzables = inalcanzables;
        RegresaABase = regresaABase;
        DistanciaTotalKm = tramos.Length == 0 ? 0 : tramos[^1].AcumuladoKm;
    }

    /// <summary>Nodo base (inicio y fin).</summary>
    public NodoDistribucion Base { get; }

    /// <summary>Paradas en el orden en que se visitan (sin la base). Copia.</summary>
    public NodoDistribucion[] Paradas => (NodoDistribucion[])_paradas.Clone();

    /// <summary>Todos los tramos del recorrido, incluido el regreso a la base, con acumulado global. Copia.</summary>
    public TramoEntrega[] Tramos => (TramoEntrega[])_tramos.Clone();

    /// <summary>Codigos de los destinos que no se pudieron alcanzar (no detienen el resto del recorrido). Copia.</summary>
    public string[] Inalcanzables => (string[])_inalcanzables.Clone();

    /// <summary>Indica si el recorrido termina en la base (<c>false</c> si desde la ultima parada no hay camino de regreso).</summary>
    public bool RegresaABase { get; }

    /// <summary>Distancia total del recorrido en km.</summary>
    public double DistanciaTotalKm { get; }

    /// <summary>Orden de visita en una linea: <c>BASE -&gt; P1 -&gt; ... -&gt; BASE</c> (sin el regreso si no hay camino).</summary>
    /// <remarks>Tiempo O(k), espacio O(k) del texto.</remarks>
    /// <returns>Las paradas.</returns>
    public string FormatearParadas()
    {
        var texto = new StringBuilder(Base.Codigo);
        foreach (NodoDistribucion parada in _paradas)
        {
            texto.Append(" -> ").Append(parada.Codigo);
        }

        return texto.Append(RegresaABase && _paradas.Length > 0 ? $" -> {Base.Codigo}" : string.Empty).ToString();
    }

    /// <summary>Recorrido en texto: orden de paradas, tramos e inalcanzables.</summary>
    /// <remarks>Tiempo O(T), espacio O(T) del texto, con T = tramos.</remarks>
    /// <returns>El recorrido.</returns>
    public string FormatearRecorrido()
    {
        var texto = new StringBuilder();
        texto.Append("Paradas: ").AppendLine(FormatearParadas());
        texto.Append(FormatoRuta.HojaDeRuta($"Recorrido desde {Base.Codigo}", _tramos, DistanciaTotalKm));
        if (_inalcanzables.Length > 0)
        {
            texto.AppendLine().Append("Inalcanzables: ").Append(string.Join(", ", _inalcanzables));
        }

        if (!RegresaABase)
        {
            texto.AppendLine().Append("Aviso: no hay camino de regreso a la base desde la ultima parada.");
        }

        return texto.ToString();
    }
}
