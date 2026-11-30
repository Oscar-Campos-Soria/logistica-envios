using System.Globalization;
using System.Text;
using Logistica.Dominio.Entidades;
using Logistica.Estructuras.NoLineales.Grafos.Algoritmos;

namespace Logistica.Servicios.Ruteo;

/// <summary>Un tramo de la hoja de ruta con los nodos completos (nombres) y la distancia acumulada.</summary>
/// <param name="Desde">Nodo donde empieza el tramo.</param>
/// <param name="Hacia">Nodo donde termina el tramo.</param>
/// <param name="DistanciaKm">Distancia de este tramo.</param>
/// <param name="AcumuladoKm">Distancia total recorrida al llegar a <paramref name="Hacia"/>.</param>
public readonly record struct TramoEntrega(NodoDistribucion Desde, NodoDistribucion Hacia, double DistanciaKm, double AcumuladoKm);

/// <summary>Ruta minima entre dos nodos, lista para la hoja del transportista. Inmutable: los arreglos se entregan como copia.</summary>
public sealed class RutaEntrega
{
    private readonly NodoDistribucion[] _camino;
    private readonly TramoEntrega[] _tramos;
    private readonly PasoDijkstra<string>[] _traza;

    internal RutaEntrega(NodoDistribucion[] camino, TramoEntrega[] tramos, double distanciaTotalKm, PasoDijkstra<string>[] traza, string tablaTraza)
    {
        _camino = camino;
        _tramos = tramos;
        _traza = traza;
        DistanciaTotalKm = distanciaTotalKm;
        TablaTraza = tablaTraza;
    }

    /// <summary>Nodo de origen.</summary>
    public NodoDistribucion Origen => _camino[0];

    /// <summary>Nodo de destino.</summary>
    public NodoDistribucion Destino => _camino[^1];

    /// <summary>Distancia total minima en km.</summary>
    public double DistanciaTotalKm { get; }

    /// <summary>Nodos del camino, del origen al destino (ambos incluidos). Copia.</summary>
    public NodoDistribucion[] Camino => (NodoDistribucion[])_camino.Clone();

    /// <summary>Tramos del camino con distancia y acumulado (vacio si origen == destino). Copia.</summary>
    public TramoEntrega[] Tramos => (TramoEntrega[])_tramos.Clone();

    /// <summary>Indica si se pidio y se incluyo la traza de Dijkstra.</summary>
    public bool TieneTraza => _traza.Length > 0;

    /// <summary>Pasos de Dijkstra (vacio si no se pidio la traza). Copia.</summary>
    public PasoDijkstra<string>[] Traza => (PasoDijkstra<string>[])_traza.Clone();

    /// <summary>Tabla de texto de la traza de Dijkstra (cadena vacia si no se pidio).</summary>
    public string TablaTraza { get; }

    /// <summary>Hoja de ruta en texto: un renglon por tramo con distancia y acumulado.</summary>
    /// <remarks>Tiempo O(L), espacio O(L) del texto.</remarks>
    /// <returns>La hoja de ruta.</returns>
    public string FormatearHojaDeRuta() => FormatoRuta.HojaDeRuta($"Ruta {Origen.Codigo} -> {Destino.Codigo}", _tramos, DistanciaTotalKm);
}

/// <summary>Formato de texto compartido por rutas y recorridos.</summary>
internal static class FormatoRuta
{
    public static string Km(double valor) => valor.ToString("0.0", CultureInfo.InvariantCulture);

    public static string HojaDeRuta(string titulo, TramoEntrega[] tramos, double totalKm)
    {
        var texto = new StringBuilder();
        texto.Append(titulo).Append(": ").Append(Km(totalKm)).AppendLine(" km");
        if (tramos.Length == 0)
        {
            texto.Append("  (sin tramos: el origen es el destino)");
            return texto.ToString();
        }

        for (int i = 0; i < tramos.Length; i++)
        {
            TramoEntrega t = tramos[i];
            texto.Append("  ").Append((i + 1).ToString(CultureInfo.InvariantCulture).PadLeft(2)).Append(". ")
                .Append(t.Desde.Codigo).Append(" (").Append(t.Desde.Nombre).Append(") -> ")
                .Append(t.Hacia.Codigo).Append(" (").Append(t.Hacia.Nombre).Append("): ")
                .Append(Km(t.DistanciaKm)).Append(" km, acumulado ").Append(Km(t.AcumuladoKm)).Append(" km");
            if (i < tramos.Length - 1)
            {
                texto.AppendLine();
            }
        }

        return texto.ToString();
    }
}
