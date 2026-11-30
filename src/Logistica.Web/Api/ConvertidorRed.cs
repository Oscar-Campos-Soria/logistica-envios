using Logistica.Dominio.Entidades;
using Logistica.Dominio.Enumeraciones;
using Logistica.Estructuras.Contratos;
using Logistica.Estructuras.Lineales;
using Logistica.Estructuras.NoLineales.Grafos.Algoritmos;
using Logistica.Servicios.AsignacionCarga;
using Logistica.Servicios.Ruteo;
using Logistica.Web.Dtos;
using Logistica.Web.Red;
using Logistica.Web.Sesion;

namespace Logistica.Web.Api;

/// <summary>Convierte la red, las rutas (con su traza de Dijkstra) y la flota en DTOs con arreglos.</summary>
public static class ConvertidorRed
{
    /// <summary>Red con coordenadas, una arista por calle y la matriz de adyacencia de los nodos que no son domicilio.</summary>
    /// <remarks>Tiempo O(V + E·g), espacio O(V + E).</remarks>
    /// <param name="red">Red logistica.</param>
    /// <returns>El DTO.</returns>
    public static RedDto Red(RedLogistica red)
    {
        ArgumentNullException.ThrowIfNull(red);
        NodoDistribucion[] nodos = red.Nodos();
        var dtos = new NodoRedDto[nodos.Length];
        for (int i = 0; i < nodos.Length; i++)
        {
            NodoDistribucion n = nodos[i];
            PosicionNodo p = DisposicionRed.Posicion(n.Codigo);
            dtos[i] = new NodoRedDto(n.Codigo, n.Nombre, n.Tipo.ToString(), n.CodigoPostal, p.X, p.Y);
        }

        return new RedDto(dtos, Aristas(red.Grafo), Matriz(red.Grafo, RedEjemplo.CodigosNoDomicilio), DisposicionRed.Ancho, DisposicionRed.Alto, RedEjemplo.DomicilioInaccesible);
    }

    /// <summary>Una arista por calle: si existe la vuelta con la misma distancia es de doble sentido y se emite una sola vez.</summary>
    private static AristaRedDto[] Aristas(IGrafoLectura<string> grafo)
    {
        string[] vertices = grafo.Vertices();
        var aristas = new ArregloDinamico<AristaRedDto>();
        for (int i = 0; i < vertices.Length; i++)
        {
            string u = vertices[i];
            foreach (string v in grafo.Vecinos(u))
            {
                double km = grafo.ObtenerPeso(u, v);
                bool doble = grafo.ExisteArista(v, u) && grafo.ObtenerPeso(v, u) == km;
                if (!doble || i < Array.IndexOf(vertices, v))
                {
                    aristas.Agregar(new AristaRedDto(u, v, km, doble));
                }
            }
        }

        return aristas.ACopiaArreglo();
    }

    private static MatrizAdyacenciaDto Matriz(IGrafoLectura<string> grafo, string[] codigos)
    {
        var filas = new double?[codigos.Length][];
        for (int i = 0; i < codigos.Length; i++)
        {
            filas[i] = new double?[codigos.Length];
            for (int j = 0; j < codigos.Length; j++)
            {
                filas[i][j] = i == j ? 0 : grafo.ExisteArista(codigos[i], codigos[j]) ? grafo.ObtenerPeso(codigos[i], codigos[j]) : null;
            }
        }

        return new MatrizAdyacenciaDto((string[])codigos.Clone(), filas);
    }

    /// <summary>Ruta minima con la traza completa (pasos y pasos + 1 estados).</summary>
    /// <remarks>Tiempo O(V · (V + E)) por copiar los estados, espacio el mismo.</remarks>
    /// <param name="ruta">Ruta calculada con traza.</param>
    /// <returns>El DTO.</returns>
    public static ResultadoRutaDto Ruta(RutaEntrega ruta)
    {
        ArgumentNullException.ThrowIfNull(ruta);
        string[] vertices = ruta.VerticesTraza;
        EstadoTrazaDijkstra<string>[] estados = ruta.EstadosTraza;
        return new ResultadoRutaDto(
            ruta.Origen.Codigo,
            ruta.Destino.Codigo,
            ruta.DistanciaTotalKm,
            Array.ConvertAll(ruta.Camino, n => n.Codigo),
            Tramos(ruta.Tramos),
            vertices,
            Array.ConvertAll(ruta.Traza, Paso),
            Array.ConvertAll(estados, e => Estado(e, vertices)),
            estados.Length == 0 ? 0 : estados[^1].EntradasDescartadas + Pendientes(estados[^1]));
    }

    /// <summary>
    /// Tras el ultimo paso solo quedan entradas obsoletas en la cola (una vigente produciria otro paso); el algoritmo las
    /// descarta al vaciarla, asi que el total de descartadas es el del ultimo estado mas estas.
    /// </summary>
    private static int Pendientes(EstadoTrazaDijkstra<string> final)
    {
        int obsoletas = 0;
        foreach (EntradaColaDijkstra<string> e in final.Cola)
        {
            obsoletas += e.Obsoleta ? 1 : 0;
        }

        return obsoletas;
    }

    private static double? Finita(double valor) => double.IsPositiveInfinity(valor) ? null : valor;

    private static PasoDijkstraDto Paso(PasoDijkstra<string> p) =>
        new(p.NumeroPaso, p.VerticeExtraido, p.DistanciaExtraida, Array.ConvertAll(p.Relajaciones, r => new RelajacionDto(r.Vecino, Finita(r.DistanciaAnterior), r.DistanciaNueva, r.Mejoro)));

    private static EstadoDijkstraDto Estado(EstadoTrazaDijkstra<string> e, string[] vertices) =>
        new(
            e.NumeroPaso,
            Array.ConvertAll(e.Distancias, Finita),
            Array.ConvertAll(e.Predecesores, p => p < 0 ? null : vertices[p]),
            e.Visitados,
            Array.ConvertAll(e.Cola, c => new EntradaColaDto(c.Vertice, c.Distancia, c.Obsoleta)),
            e.EntradasDescartadas);

    /// <summary>Tramos de una ruta o recorrido.</summary>
    /// <param name="tramos">Tramos.</param>
    /// <returns>Arreglo nuevo.</returns>
    public static TramoDto[] Tramos(TramoEntrega[] tramos) =>
        Array.ConvertAll(tramos, t => new TramoDto(t.Desde.Codigo, t.Hacia.Codigo, t.DistanciaKm, t.AcumuladoKm));

    /// <summary>Flota con la carga de cada vehiculo y los contadores del reparto.</summary>
    /// <param name="estado">Sesion.</param>
    /// <returns>El DTO.</returns>
    public static FlotaDto Flota(EstadoSesion estado)
    {
        ArgumentNullException.ThrowIfNull(estado);
        var s = estado.Sistema;
        VehiculoFlotaDto[] vehiculos = Array.ConvertAll(
            s.Flota, v => new VehiculoFlotaDto(v.Placa, v.CapacidadKg, v.CargaActualKg, v.Estado.ToString(), v.CodigoNodoBase, ConvertidorDtos.Pedidos(v.Pedidos())));
        return new FlotaDto(vehiculos, s.Reparto.CantidadEntregados, s.Reparto.CantidadEntregasFallidas, s.Despacho.CantidadPendientesDeCarga, s.Despacho.PendientesEnCola);
    }

    /// <summary>Resultado de asignar pendientes.</summary>
    /// <param name="r">Resultado del servicio.</param>
    /// <param name="estado">Sesion (para la flota actualizada).</param>
    /// <returns>El DTO.</returns>
    public static ResultadoAsignarDto Asignacion(ResultadoAsignacion r, EstadoSesion estado)
    {
        ArgumentNullException.ThrowIfNull(r);
        return new ResultadoAsignarDto(
            Array.ConvertAll(r.Asignaciones, a => new AsignacionDto(a.Folio, a.Placa, a.PesoKg, a.Origen.ToString())),
            Array.ConvertAll(r.Rechazados, p => new RechazoDto(p.Folio, p.PesoKg, p.Motivo)),
            r.Motivo.ToString(),
            r.FolioDetenido,
            r.DescripcionMotivo,
            Flota(estado));
    }

    /// <summary>Recorrido actual (en ruta) o planificado para la carga (en base).</summary>
    /// <param name="estado">Sesion.</param>
    /// <param name="placa">Placa.</param>
    /// <returns>El DTO.</returns>
    public static RecorridoDto Recorrido(EstadoSesion estado, string placa)
    {
        ArgumentNullException.ThrowIfNull(estado);
        Vehiculo vehiculo = estado.Sistema.Reparto.ObtenerVehiculo(placa);
        bool enRuta = vehiculo.Estado == EstadoVehiculo.EnRuta;
        RecorridoVehiculo r = enRuta ? estado.Sistema.Reparto.RecorridoActual(placa) : estado.Sistema.Ruteo.PlanificarRecorrido(vehiculo);
        return new RecorridoDto(
            vehiculo.Placa, r.Base.Codigo, enRuta, Array.ConvertAll(r.Paradas, p => p.Codigo), Tramos(r.Tramos), r.Inalcanzables, r.RegresaABase, r.DistanciaTotalKm);
    }
}
