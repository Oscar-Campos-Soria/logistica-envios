using System.Globalization;
using System.Text;
using Logistica.Estructuras.Excepciones;
using Logistica.Estructuras.Lineales;

namespace Logistica.Estructuras.NoLineales.Grafos.Algoritmos;

/// <summary>
/// Resultado de <see cref="Dijkstra.Calcular{T}"/>: distancias minimas y arbol de predecesores desde el origen.
/// Es una FOTO del grafo al momento del calculo: si despues se agregan vertices o aristas, hay que recalcular.
/// </summary>
/// <remarks>Espacio O(V) (mas O(V + E) si se registro la traza).</remarks>
/// <typeparam name="T">Tipo del vertice.</typeparam>
public sealed class ResultadoDijkstra<T>
    where T : notnull
{
    private readonly GrafoPonderado<T> _grafo;
    private readonly int _indiceOrigen;
    private readonly T[] _vertices;
    private readonly double[] _distancias;
    private readonly int[] _predecesores;
    private readonly double[] _pesoDesdePredecesor;
    private readonly PasoDijkstra<T>[]? _traza;

    internal ResultadoDijkstra(
        GrafoPonderado<T> grafo,
        int indiceOrigen,
        T[] vertices,
        double[] distancias,
        int[] predecesores,
        double[] pesoDesdePredecesor,
        PasoDijkstra<T>[]? traza,
        int entradasDescartadas)
    {
        _grafo = grafo;
        _indiceOrigen = indiceOrigen;
        _vertices = vertices;
        _distancias = distancias;
        _predecesores = predecesores;
        _pesoDesdePredecesor = pesoDesdePredecesor;
        _traza = traza;
        EntradasDescartadas = entradasDescartadas;
    }

    /// <summary>Vertice de origen del calculo.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public T Origen => _vertices[_indiceOrigen];

    /// <summary>Entradas obsoletas que la eliminacion perezosa descarto al desencolar (metrica para el reporte).</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public int EntradasDescartadas { get; }

    /// <summary>Indica si se pidio registrar la traza.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public bool TrazaRegistrada => _traza is not null;

    /// <summary>Pasos del algoritmo en orden de extraccion. Arreglo vacio si no se pidio <c>registrarTraza</c>.</summary>
    /// <remarks>Tiempo O(V) (copia del arreglo), espacio O(V).</remarks>
    public PasoDijkstra<T>[] Traza
    {
        get
        {
            if (_traza is null)
            {
                return Array.Empty<PasoDijkstra<T>>();
            }

            var copia = new PasoDijkstra<T>[_traza.Length];
            for (int i = 0; i < copia.Length; i++)
            {
                copia[i] = _traza[i];
            }

            return copia;
        }
    }

    /// <summary>Distancia minima desde el origen; <see cref="double.PositiveInfinity"/> si el destino es inalcanzable.</summary>
    /// <remarks>Tiempo O(1) promedio, espacio O(1).</remarks>
    /// <param name="destino">Vertice destino.</param>
    /// <returns>La distancia minima.</returns>
    /// <exception cref="ClaveNoEncontradaException">Si el destino no existia en el grafo al momento del calculo.</exception>
    public double DistanciaA(T destino) => _distancias[Indice(destino)];

    /// <summary>Indica si existe un camino desde el origen hasta el destino.</summary>
    /// <remarks>Tiempo O(1) promedio, espacio O(1).</remarks>
    /// <param name="destino">Vertice destino.</param>
    /// <returns><c>true</c> si el destino es alcanzable.</returns>
    /// <exception cref="ClaveNoEncontradaException">Si el destino no existia en el grafo al momento del calculo.</exception>
    public bool ExisteCamino(T destino) => !double.IsPositiveInfinity(_distancias[Indice(destino)]);

    /// <summary>
    /// Camino minimo como secuencia de vertices desde el origen hasta el destino (ambos incluidos).
    /// Se reconstruye RECURSIVAMENTE siguiendo los predecesores (ver <see cref="ReconstruirRecursivo"/>).
    /// </summary>
    /// <remarks>
    /// Tiempo O(L) y espacio O(L), con L = numero de vertices del camino; la recursion usa O(L) de pila de llamadas
    /// (L &lt;= V). En el peor caso, un camino lineal, L = V.
    /// </remarks>
    /// <param name="destino">Vertice destino.</param>
    /// <returns>Arreglo nuevo [origen, ..., destino]; [origen] si destino == origen.</returns>
    /// <exception cref="CaminoInexistenteException">Si el destino es inalcanzable.</exception>
    /// <exception cref="ClaveNoEncontradaException">Si el destino no existia en el grafo al momento del calculo.</exception>
    public T[] CaminoHacia(T destino)
    {
        int indice = IndiceAlcanzable(destino);
        var acumulado = new ArregloDinamico<T>();
        ReconstruirRecursivo(indice, acumulado);
        return acumulado.ACopiaArreglo();
    }

    /// <summary>Hoja de ruta del transportista: un tramo por cada arista del camino minimo, con su costo acumulado.</summary>
    /// <remarks>Tiempo O(L), espacio O(L).</remarks>
    /// <param name="destino">Vertice destino.</param>
    /// <returns>Tramos en orden; arreglo vacio si destino == origen.</returns>
    /// <exception cref="CaminoInexistenteException">Si el destino es inalcanzable.</exception>
    /// <exception cref="ClaveNoEncontradaException">Si el destino no existia en el grafo al momento del calculo.</exception>
    public TramoRuta<T>[] HojaDeRuta(T destino)
    {
        int indice = IndiceAlcanzable(destino);
        int tramos = 0;
        for (int v = indice; v != _indiceOrigen; v = _predecesores[v])
        {
            tramos++;
        }

        var hoja = new TramoRuta<T>[tramos];
        for (int v = indice, k = tramos - 1; v != _indiceOrigen; v = _predecesores[v], k--)
        {
            int u = _predecesores[v];
            hoja[k] = new TramoRuta<T>(_vertices[u], _vertices[v], _pesoDesdePredecesor[v], _distancias[v]);
        }

        return hoja;
    }

    /// <summary>
    /// Tabla de texto alineada con la traza: una fila por paso (paso | extraido | dist | relajaciones).
    /// En cada relajacion: <c>vecino: anterior -&gt; candidata</c> y <c>(mejora)</c> o <c>(no)</c>.
    /// </summary>
    /// <remarks>Tiempo O(V + E), espacio O(V + E) del texto.</remarks>
    /// <returns>La tabla, o una linea indicando que la traza no se registro.</returns>
    public string FormatearTablaTraza()
    {
        if (_traza is null)
        {
            return "(traza no registrada: use Dijkstra.Calcular(..., registrarTraza: true))";
        }

        const string Paso = "Paso";
        const string Extraido = "Extraido";
        const string Dist = "Dist";
        const string Relajaciones = "Relajaciones";

        var celdasExtraido = new string[_traza.Length];
        var celdasDist = new string[_traza.Length];
        var celdasRelajaciones = new string[_traza.Length];
        int anchoPaso = Paso.Length;
        int anchoExtraido = Extraido.Length;
        int anchoDist = Dist.Length;
        for (int i = 0; i < _traza.Length; i++)
        {
            PasoDijkstra<T> paso = _traza[i];
            celdasExtraido[i] = paso.VerticeExtraido.ToString() ?? string.Empty;
            celdasDist[i] = Numero(paso.DistanciaExtraida);
            celdasRelajaciones[i] = DescribirRelajaciones(paso.Relajaciones);
            anchoPaso = Maximo(anchoPaso, paso.NumeroPaso.ToString(CultureInfo.InvariantCulture).Length);
            anchoExtraido = Maximo(anchoExtraido, celdasExtraido[i].Length);
            anchoDist = Maximo(anchoDist, celdasDist[i].Length);
        }

        var texto = new StringBuilder();
        texto.Append("Dijkstra desde '").Append(Origen).AppendLine("'");
        texto.Append(Paso.PadLeft(anchoPaso)).Append(" | ")
            .Append(Extraido.PadRight(anchoExtraido)).Append(" | ")
            .Append(Dist.PadLeft(anchoDist)).Append(" | ")
            .AppendLine(Relajaciones);
        texto.Append('-', anchoPaso).Append("-+-")
            .Append('-', anchoExtraido).Append("-+-")
            .Append('-', anchoDist).Append("-+-")
            .Append('-', Relajaciones.Length).AppendLine();
        for (int i = 0; i < _traza.Length; i++)
        {
            texto.Append(_traza[i].NumeroPaso.ToString(CultureInfo.InvariantCulture).PadLeft(anchoPaso)).Append(" | ")
                .Append(celdasExtraido[i].PadRight(anchoExtraido)).Append(" | ")
                .Append(celdasDist[i].PadLeft(anchoDist)).Append(" | ")
                .AppendLine(celdasRelajaciones[i]);
        }

        texto.Append("Entradas obsoletas descartadas (eliminacion perezosa): ")
            .Append(EntradasDescartadas.ToString(CultureInfo.InvariantCulture));
        return texto.ToString();
    }

    /// <summary>
    /// Agrega a <paramref name="acumulado"/> el camino desde el origen hasta <paramref name="vertice"/>.
    /// Primero RECURRE al predecesor (asi los vertices quedan en orden origen -> destino sin invertir nada)
    /// y despues agrega el vertice actual. Caso base: el origen, que no tiene predecesor.
    /// </summary>
    /// <remarks>
    /// Profundidad de recursion = numero de vertices del camino, O(L) con L &lt;= V. Termina porque los
    /// predecesores forman un arbol con raiz en el origen (cada predecesor tiene distancia estrictamente menor,
    /// o igual con aristas de peso 0, pero nunca forma ciclos porque solo se asigna al relajar desde un vertice
    /// ya extraido hacia uno no visitado).
    /// </remarks>
    private void ReconstruirRecursivo(int vertice, ArregloDinamico<T> acumulado)
    {
        if (vertice == _indiceOrigen)
        {
            acumulado.Agregar(_vertices[vertice]); // caso base
            return;
        }

        ReconstruirRecursivo(_predecesores[vertice], acumulado);
        acumulado.Agregar(_vertices[vertice]);
    }

    private int Indice(T destino)
    {
        int indice = _grafo.IndiceDe(destino);
        if (indice >= _vertices.Length)
        {
            throw new ClaveNoEncontradaException($"El vertice '{destino}' se agrego despues del calculo de Dijkstra; recalcule.");
        }

        return indice;
    }

    private int IndiceAlcanzable(T destino)
    {
        int indice = Indice(destino);
        if (double.IsPositiveInfinity(_distancias[indice]))
        {
            throw new CaminoInexistenteException($"No existe camino de '{Origen}' a '{destino}'.");
        }

        return indice;
    }

    private string DescribirRelajaciones(RelajacionDijkstra<T>[] relajaciones)
    {
        if (relajaciones.Length == 0)
        {
            return "(sin vecinos por visitar)";
        }

        var texto = new StringBuilder();
        for (int i = 0; i < relajaciones.Length; i++)
        {
            RelajacionDijkstra<T> r = relajaciones[i];
            if (i > 0)
            {
                texto.Append("; ");
            }

            texto.Append(r.Vecino).Append(": ")
                .Append(Numero(r.DistanciaAnterior)).Append(" -> ")
                .Append(Numero(r.DistanciaNueva))
                .Append(r.Mejoro ? " (mejora)" : " (no)");
        }

        return texto.ToString();
    }

    private static string Numero(double valor) =>
        double.IsPositiveInfinity(valor) ? "inf" : valor.ToString("0.##", CultureInfo.InvariantCulture);

    private static int Maximo(int a, int b) => a > b ? a : b;
}
