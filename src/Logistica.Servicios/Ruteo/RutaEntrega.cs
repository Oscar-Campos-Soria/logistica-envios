using Logistica.Dominio.Entidades;
using Logistica.Estructuras.NoLineales.Grafos.Algoritmos;

namespace Logistica.Servicios.Ruteo;

/// <summary>Ruta minima entre dos nodos, lista para la hoja del transportista. Inmutable: los arreglos se entregan como copia.</summary>
public sealed class RutaEntrega
{
    private readonly NodoDistribucion[] _camino;
    private readonly TramoEntrega[] _tramos;
    private readonly PasoDijkstra<string>[] _traza;
    private readonly EstadoTrazaDijkstra<string>[] _estados;
    private readonly string[] _vertices;

    internal RutaEntrega(NodoDistribucion[] camino, TramoEntrega[] tramos, double distanciaTotalKm, ResultadoDijkstra<string>? conTraza)
    {
        _camino = camino;
        _tramos = tramos;
        DistanciaTotalKm = distanciaTotalKm;
        _traza = conTraza?.Traza ?? Array.Empty<PasoDijkstra<string>>();
        _estados = conTraza?.Reproducir() ?? Array.Empty<EstadoTrazaDijkstra<string>>();
        _vertices = conTraza?.Vertices() ?? Array.Empty<string>();
        TablaTraza = conTraza?.FormatearTablaTraza() ?? string.Empty;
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

    /// <summary>Estados de Dijkstra para animar la traza: <c>Traza.Length + 1</c> (vacio si no se pidio la traza). Copia.</summary>
    public EstadoTrazaDijkstra<string>[] EstadosTraza => (EstadoTrazaDijkstra<string>[])_estados.Clone();

    /// <summary>Codigos de los nodos en el orden de los indices de <see cref="EstadosTraza"/> (vacio sin traza). Copia.</summary>
    public string[] VerticesTraza => (string[])_vertices.Clone();

    /// <summary>Tabla de texto de la traza de Dijkstra (cadena vacia si no se pidio).</summary>
    public string TablaTraza { get; }

    /// <summary>Hoja de ruta en texto: un renglon por tramo con distancia y acumulado.</summary>
    /// <remarks>Tiempo O(L), espacio O(L) del texto.</remarks>
    /// <returns>La hoja de ruta.</returns>
    public string FormatearHojaDeRuta() => FormatoRuta.HojaDeRuta($"Ruta {Origen.Codigo} -> {Destino.Codigo}", _tramos, DistanciaTotalKm);
}
