using System.Diagnostics;
using Logistica.Consola.EntradaSalida;
using Logistica.Dominio.Entidades;
using Logistica.Dominio.Enumeraciones;
using Logistica.Servicios.AsignacionCarga;
using Logistica.Servicios.Catalogo;
using Logistica.Servicios.Ruteo;

namespace Logistica.Consola;

/// <summary>Vistas de texto compartidas por los menus y la demostracion. Solo formatean lo que devuelven los servicios.</summary>
public static class Presentador
{
    /// <summary>Una linea con los datos de un pedido.</summary>
    /// <param name="pedido">Pedido.</param>
    /// <returns>Texto.</returns>
    public static string Pedido(Pedido pedido) =>
        $"Folio {pedido.Folio,5} | {pedido.Prioridad,-8} | {Formato.Numero(pedido.PesoTotalKg),6} kg | {pedido.CantidadPaquetes} paq. | {pedido.Cliente.NodoDomicilio} | {pedido.Estado}";

    /// <summary>Estado del despacho: buffer y cola.</summary>
    /// <param name="consola">Consola.</param>
    /// <param name="contexto">Contexto.</param>
    public static void EstadoDespacho(IConsola consola, ContextoAplicacion contexto)
    {
        consola.EscribirLinea($"Buffer de recepcion: {contexto.DescripcionBuffer}");
        consola.EscribirLinea($"Pendientes en buffer: {contexto.Despacho.PendientesEnBuffer}");
        consola.EscribirLinea($"Pendientes en cola:   {contexto.Despacho.PendientesEnCola}");
        consola.EscribirLinea($"Despachados pendientes de carga: {contexto.Despacho.CantidadPendientesDeCarga}");
        consola.EscribirLinea($"Descartados (cancelados al llegar al frente): {contexto.Despacho.PedidosDescartados}");
        consola.EscribirLinea(contexto.Despacho.IntentarVerSiguiente(out Pedido? siguiente)
            ? $"Siguiente a despachar: {Pedido(siguiente)}"
            : "Siguiente a despachar: (cola vacia)");
    }

    /// <summary>
    /// Busca una guia con la tabla hash y con busqueda secuencial, midiendo ambos tiempos con <see cref="Stopwatch"/>.
    /// Es una medicion de UNA busqueda (orientativa); las mediciones rigurosas estan en el benchmark.
    /// </summary>
    /// <param name="consola">Consola.</param>
    /// <param name="catalogo">Catalogo.</param>
    /// <param name="guia">Guia a buscar.</param>
    public static void CompararBusquedas(IConsola consola, ServicioCatalogo catalogo, string guia)
    {
        // Calentamiento sin medir: la primera llamada incluye la compilacion JIT y sesgaria la comparacion.
        bool existe = catalogo.IntentarObtenerPorGuia(guia, out _);
        if (existe)
        {
            catalogo.BuscarSecuencial(guia);
        }

        long t0 = Stopwatch.GetTimestamp();
        bool encontrada = catalogo.IntentarObtenerPorGuia(guia, out Paquete? paquete);
        long t1 = Stopwatch.GetTimestamp();
        if (!encontrada)
        {
            consola.EscribirColor($"Tabla hash: la guia {guia} no existe ({Formato.Microsegundos(t0, t1)}).", ColorMensaje.Aviso);
            return;
        }

        long t2 = Stopwatch.GetTimestamp();
        catalogo.BuscarSecuencial(guia);
        long t3 = Stopwatch.GetTimestamp();
        consola.EscribirColor($"Encontrada: {paquete}", ColorMensaje.Exito);
        consola.EscribirLinea($"  Tabla hash (O(1) promedio):   {Formato.Microsegundos(t0, t1)}");
        consola.EscribirLinea($"  Busqueda secuencial (O(n)):   {Formato.Microsegundos(t2, t3)}");
        Metricas(consola, catalogo.Metricas());
    }

    /// <summary>Metricas de los indices del catalogo.</summary>
    /// <param name="consola">Consola.</param>
    /// <param name="m">Metricas.</param>
    public static void Metricas(IConsola consola, MetricasCatalogo m)
    {
        consola.EscribirLinea($"  Paquetes: {m.Paquetes} | cubetas: {m.Cubetas} (ocupadas {m.CubetasOcupadas}) | factor de carga: {Formato.Numero(m.FactorCarga)}");
        consola.EscribirLinea($"  Cadena mas larga: {m.LongitudMaximaCadena} | rehashes: {m.TotalRehashes} | altura del AVL: {m.AlturaAvl}");
    }

    /// <summary>Flota con barra de ocupacion.</summary>
    /// <param name="consola">Consola.</param>
    /// <param name="flota">Vehiculos.</param>
    public static void Flota(IConsola consola, Vehiculo[] flota)
    {
        for (int i = 0; i < flota.Length; i++)
        {
            Vehiculo v = flota[i];
            consola.EscribirLinea(
                $"  {i + 1}) {v.Placa,-8} {Formato.Barra(v.CargaActualKg, v.CapacidadKg)}{(v.Estado == EstadoVehiculo.EnRuta ? " [EN RUTA]" : string.Empty)}  {Formato.Numero(v.CargaActualKg)}/{Formato.Numero(v.CapacidadKg)} kg, {v.CantidadPedidos} pedido(s), base {v.CodigoNodoBase}");
        }
    }

    /// <summary>Resultado de una corrida de asignacion.</summary>
    /// <param name="consola">Consola.</param>
    /// <param name="resultado">Resultado.</param>
    public static void ResultadoAsignacion(IConsola consola, ResultadoAsignacion resultado)
    {
        AsignacionPedido[] asignaciones = resultado.Asignaciones;
        consola.EscribirColor($"Asignados: {asignaciones.Length} | rechazados: {resultado.Rechazados.Length}", ColorMensaje.Exito);
        foreach (AsignacionPedido a in asignaciones)
        {
            string origen = a.Origen == OrigenAsignacion.PendientesDeCarga ? " [ya despachado]" : string.Empty;
            consola.EscribirLinea($"  Folio {a.Folio,5} -> {a.Placa} ({Formato.Numero(a.PesoKg)} kg){origen}");
        }

        foreach (PedidoRechazado r in resultado.Rechazados)
        {
            consola.EscribirColor($"  Rechazado folio {r.Folio}: {r.Motivo}", ColorMensaje.Aviso);
        }

        consola.EscribirColor($"Motivo de detencion: {resultado.Motivo}. {resultado.DescripcionMotivo}", ColorMensaje.Aviso);
    }

    /// <summary>Ruta con traza opcional y hoja de ruta.</summary>
    /// <param name="consola">Consola.</param>
    /// <param name="ruta">Ruta.</param>
    public static void Ruta(IConsola consola, RutaEntrega ruta)
    {
        if (ruta.TieneTraza)
        {
            consola.EscribirLinea(ruta.TablaTraza);
            consola.EscribirLinea();
        }

        consola.EscribirColor(ruta.FormatearHojaDeRuta(), ColorMensaje.Exito);
    }

    /// <summary>Los primeros paquetes de un lote ordenado.</summary>
    /// <param name="consola">Consola.</param>
    /// <param name="lote">Lote.</param>
    /// <param name="cuantos">Cuantos mostrar.</param>
    public static void PrimerosPaquetes(IConsola consola, Paquete[] lote, int cuantos)
    {
        for (int i = 0; i < lote.Length && i < cuantos; i++)
        {
            consola.EscribirLinea($"  {i + 1,2}. {lote[i]}");
        }
    }
}
