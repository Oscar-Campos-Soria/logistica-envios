using Logistica.Dominio.Entidades;
using Logistica.Estructuras.Excepciones;
using Logistica.Estructuras.Lineales;
using Logistica.Estructuras.NoLineales.Grafos.Algoritmos;
using Logistica.Estructuras.NoLineales.Hash;

namespace Logistica.Servicios.Ruteo;

/// <summary>
/// Rutas minimas (Dijkstra) sobre una <see cref="RedLogistica"/>, con CACHE de resultados por origen y
/// planificacion de recorridos con varias paradas.
/// </summary>
/// <remarks>
/// <para><b>Cache.</b> Un solo Dijkstra desde un origen da las distancias y los caminos a TODOS los destinos, asi que el
/// resultado se guarda en una <see cref="TablaHash{TClave, TValor}"/> origen -&gt; resultado. Si la
/// <see cref="RedLogistica.Version"/> cambio desde que se lleno, la cache se vacia completa antes de responder (un tramo
/// nuevo o eliminado puede cambiar cualquier camino). Espacio O(c · V), con c = origenes en cache.</para>
/// </remarks>
public sealed class ServicioRuteo
{
    private readonly RedLogistica _red;
    private readonly TablaHash<string, ResultadoDijkstra<string>> _cache = new();
    private int _versionCache;

    /// <summary>Crea el servicio sobre la red dada.</summary>
    /// <param name="red">Red logistica.</param>
    /// <exception cref="ArgumentNullException">Si la red es <c>null</c>.</exception>
    public ServicioRuteo(RedLogistica red)
    {
        _red = red ?? throw new ArgumentNullException(nameof(red));
        _versionCache = red.Version;
    }

    /// <summary>Numero de veces que se ejecuto Dijkstra (fallos de cache).</summary>
    public int CalculosDijkstra { get; private set; }

    /// <summary>Numero de consultas resueltas desde la cache.</summary>
    public int AciertosCache { get; private set; }

    /// <summary>Numero de veces que la cache se vacio porque la red cambio.</summary>
    public int InvalidacionesCache { get; private set; }

    /// <summary>Origenes con resultado guardado en la cache.</summary>
    public int OrigenesEnCache => _cache.Contar;

    /// <summary>Ruta minima de <paramref name="codigoOrigen"/> a <paramref name="codigoDestino"/>.</summary>
    /// <remarks>
    /// Tiempo O((V + E) log V) si el origen no esta en cache; O(L) si esta (L = nodos del camino). Espacio O(V) por
    /// origen en cache + O(L) de la ruta.
    /// </remarks>
    /// <param name="codigoOrigen">Codigo del nodo de origen.</param>
    /// <param name="codigoDestino">Codigo del nodo de destino.</param>
    /// <param name="conTraza">Si es <c>true</c>, incluye la traza paso a paso de Dijkstra.</param>
    /// <returns>La ruta.</returns>
    /// <exception cref="ClaveNoEncontradaException">Si algun nodo no existe.</exception>
    /// <exception cref="CaminoInexistenteException">Si el destino es inalcanzable (el mensaje nombra ambos nodos).</exception>
    public RutaEntrega CalcularRuta(string codigoOrigen, string codigoDestino, bool conTraza = false)
    {
        NodoDistribucion origen = _red.ObtenerNodo(codigoOrigen);
        NodoDistribucion destino = _red.ObtenerNodo(codigoDestino);
        ResultadoDijkstra<string> resultado = Resultado(codigoOrigen, conTraza);
        if (!resultado.ExisteCamino(codigoDestino))
        {
            throw new CaminoInexistenteException(
                $"No existe ruta de {origen.Codigo} ({origen.Nombre}) a {destino.Codigo} ({destino.Nombre}): el destino es inalcanzable en la red.");
        }

        string[] codigos = resultado.CaminoHacia(codigoDestino);
        var camino = new NodoDistribucion[codigos.Length];
        for (int i = 0; i < codigos.Length; i++)
        {
            camino[i] = _red.ObtenerNodo(codigos[i]);
        }

        var tramos = new ArregloDinamico<TramoEntrega>();
        double acumulado = 0;
        AgregarTramos(resultado, codigoDestino, tramos, ref acumulado);
        return new RutaEntrega(
            camino,
            tramos.ACopiaArreglo(),
            resultado.DistanciaA(codigoDestino),
            conTraza ? resultado.Traza : Array.Empty<PasoDijkstra<string>>(),
            conTraza ? resultado.FormatearTablaTraza() : string.Empty);
    }

    /// <summary>
    /// Recorrido con varias paradas por la heuristica del VECINO MAS CERCANO: desde la posicion actual se va al destino
    /// pendiente con menor distancia minima (Dijkstra), hasta visitar todos, y al final se regresa a la base.
    /// </summary>
    /// <remarks>
    /// <para>Encontrar el recorrido OPTIMO que visita k paradas y regresa es el problema del AGENTE VIAJERO (TSP),
    /// NP-dificil: probar todos los ordenes costaria O(k!). El vecino mas cercano es una heuristica voraz que da un
    /// recorrido razonable (no necesariamente optimo) en tiempo polinomial.</para>
    /// <para>Complejidad: la cota directa es O(k^2 · (V + E) log V) (k pasos, y en cada uno se miden hasta k candidatos).
    /// Como un Dijkstra desde la posicion actual da la distancia a TODOS los candidatos a la vez y se guarda en cache,
    /// aqui se ejecutan a lo mas k + 2 Dijkstra: O(k · (V + E) log V + k^2). Espacio O(k · V) por la cache.</para>
    /// <para>Se ignoran destinos repetidos y la propia base. Los destinos inalcanzables (desde la base o desde la
    /// posicion actual cuando ya no queda ninguno alcanzable) se reportan en <see cref="RecorridoVehiculo.Inalcanzables"/>
    /// y no detienen el resto. A igual distancia gana el que aparece primero en <paramref name="destinos"/>.</para>
    /// </remarks>
    /// <param name="codigoBase">Codigo del nodo base del vehiculo.</param>
    /// <param name="destinos">Codigos de las paradas.</param>
    /// <returns>El recorrido planificado.</returns>
    /// <exception cref="ArgumentNullException">Si los destinos o alguno de ellos es <c>null</c>.</exception>
    /// <exception cref="ClaveNoEncontradaException">Si la base o algun destino no existe en la red.</exception>
    public RecorridoVehiculo PlanificarRecorrido(string codigoBase, string[] destinos)
    {
        NodoDistribucion nodoBase = _red.ObtenerNodo(codigoBase);
        ArgumentNullException.ThrowIfNull(destinos);

        var pendientes = new ArregloDinamico<string>();
        var inalcanzables = new ArregloDinamico<string>();
        ClasificarDestinos(codigoBase, destinos, pendientes, inalcanzables);

        var paradas = new ArregloDinamico<NodoDistribucion>();
        var tramos = new ArregloDinamico<TramoEntrega>();
        double acumulado = 0;
        string actual = codigoBase;
        while (!pendientes.EstaVacia)
        {
            ResultadoDijkstra<string> desdeActual = Resultado(actual, conTraza: false);
            int mejor = IndiceMasCercano(desdeActual, pendientes);
            if (mejor < 0)
            {
                // Ninguno de los que quedan se alcanza desde aqui (calles de un solo sentido).
                foreach (string restante in pendientes)
                {
                    inalcanzables.Agregar(restante);
                }

                break;
            }

            string siguiente = pendientes.EliminarEn(mejor);
            AgregarTramos(desdeActual, siguiente, tramos, ref acumulado);
            paradas.Agregar(_red.ObtenerNodo(siguiente));
            actual = siguiente;
        }

        bool regresa = RegresarABase(actual, codigoBase, tramos, ref acumulado);
        return new RecorridoVehiculo(nodoBase, paradas.ACopiaArreglo(), tramos.ACopiaArreglo(), inalcanzables.ACopiaArreglo(), regresa);
    }

    /// <summary>
    /// Valida los destinos, descarta repetidos y la propia base, y los separa en alcanzables desde la base
    /// (<paramref name="pendientes"/>, en el orden recibido) e <paramref name="inalcanzables"/>.
    /// </summary>
    /// <remarks>Tiempo O(k) mas un Dijkstra desde la base (o cache); espacio O(k).</remarks>
    private void ClasificarDestinos(
        string codigoBase, string[] destinos, ArregloDinamico<string> pendientes, ArregloDinamico<string> inalcanzables)
    {
        var vistos = new TablaHash<string, bool>();
        ResultadoDijkstra<string> desdeBase = Resultado(codigoBase, conTraza: false);
        foreach (string destino in destinos)
        {
            _red.ObtenerNodo(destino ?? throw new ArgumentNullException(nameof(destinos), "Un destino es null."));
            if (destino == codigoBase || vistos.Contiene(destino))
            {
                continue;
            }

            vistos.Agregar(destino, true);
            if (desdeBase.ExisteCamino(destino))
            {
                pendientes.Agregar(destino);
            }
            else
            {
                inalcanzables.Agregar(destino);
            }
        }
    }

    /// <summary>Indice del pendiente mas cercano (el primero en empate); -1 si ninguno es alcanzable. O(k).</summary>
    private static int IndiceMasCercano(ResultadoDijkstra<string> desdeActual, ArregloDinamico<string> pendientes)
    {
        int mejor = -1;
        double mejorDistancia = double.PositiveInfinity;
        for (int i = 0; i < pendientes.Contar; i++)
        {
            double distancia = desdeActual.DistanciaA(pendientes[i]);
            if (distancia < mejorDistancia)
            {
                mejorDistancia = distancia;
                mejor = i;
            }
        }

        return mejor;
    }

    /// <summary>Agrega los tramos de regreso a la base si existe camino. <c>true</c> si el recorrido cierra en la base.</summary>
    private bool RegresarABase(string actual, string codigoBase, ArregloDinamico<TramoEntrega> tramos, ref double acumulado)
    {
        if (actual == codigoBase)
        {
            return true;
        }

        ResultadoDijkstra<string> desdeUltima = Resultado(actual, conTraza: false);
        if (!desdeUltima.ExisteCamino(codigoBase))
        {
            return false;
        }

        AgregarTramos(desdeUltima, codigoBase, tramos, ref acumulado);
        return true;
    }

    /// <summary>Recorrido de un vehiculo desde su base hasta los domicilios de los pedidos que tiene cargados.</summary>
    /// <remarks>Igual que <see cref="PlanificarRecorrido(string, string[])"/>, con k = pedidos cargados.</remarks>
    /// <param name="vehiculo">Vehiculo con su carga.</param>
    /// <returns>El recorrido planificado.</returns>
    /// <exception cref="ArgumentNullException">Si el vehiculo es <c>null</c>.</exception>
    /// <exception cref="ClaveNoEncontradaException">Si la base o algun domicilio no existe en la red.</exception>
    public RecorridoVehiculo PlanificarRecorrido(Vehiculo vehiculo)
    {
        ArgumentNullException.ThrowIfNull(vehiculo);
        Pedido[] pedidos = vehiculo.Pedidos();
        var destinos = new string[pedidos.Length];
        for (int i = 0; i < pedidos.Length; i++)
        {
            destinos[i] = pedidos[i].Cliente.NodoDomicilio;
        }

        return PlanificarRecorrido(vehiculo.CodigoNodoBase, destinos);
    }

    private ResultadoDijkstra<string> Resultado(string origen, bool conTraza)
    {
        if (_red.Version != _versionCache)
        {
            _cache.Limpiar();
            _versionCache = _red.Version;
            InvalidacionesCache++;
        }

        if (_cache.IntentarObtener(origen, out ResultadoDijkstra<string>? guardado) && (!conTraza || guardado.TrazaRegistrada))
        {
            AciertosCache++;
            return guardado;
        }

        ResultadoDijkstra<string> calculado = Dijkstra.Calcular(_red.GrafoInterno, origen, conTraza);
        CalculosDijkstra++;
        _cache[origen] = calculado;
        return calculado;
    }

    private void AgregarTramos(ResultadoDijkstra<string> resultado, string destino, ArregloDinamico<TramoEntrega> tramos, ref double acumulado)
    {
        foreach (TramoRuta<string> tramo in resultado.HojaDeRuta(destino))
        {
            acumulado += tramo.Peso;
            tramos.Agregar(new TramoEntrega(_red.ObtenerNodo(tramo.Desde), _red.ObtenerNodo(tramo.Hacia), tramo.Peso, acumulado));
        }
    }
}
