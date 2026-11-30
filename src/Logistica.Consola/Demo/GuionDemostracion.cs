using System.Diagnostics;
using Logistica.Consola.EntradaSalida;
using Logistica.Consola.Menus;
using Logistica.Dominio.Entidades;
using Logistica.Dominio.Enumeraciones;
using Logistica.Servicios.Auditoria;
using Logistica.Servicios.Lotes;

namespace Logistica.Consola.Demo;

/// <summary>
/// Guion automatico y numerado que recorre todas las estructuras del proyecto con datos de semilla fija. Antes de cada
/// seccion imprime su titulo y (salvo <c>--sin-pausa</c>) espera Enter.
/// </summary>
public sealed class GuionDemostracion
{
    /// <summary>Titulos de las secciones, en orden (las pruebas verifican que todos aparezcan).</summary>
    public static readonly string[] TitulosSecciones =
    {
        "1. Recepcion de 30 pedidos (buffer FIFO)",
        "2. Procesar la recepcion (cola de prioridad: monticulo binario)",
        "3. Despachar 3 pedidos y deshacer 1 (pila de auditoria)",
        "4. Buscar una guia: tabla hash contra busqueda secuencial",
        "5. Asignar la carga a la flota (best-fit en orden de prioridad)",
        "6. Ruta ALM-01 -> DOM-07 con traza de Dijkstra (grafo)",
        "7. Recorrido de un vehiculo (vecino mas cercano)",
        "8. Ordenar un lote de 10,000 paquetes por peso (QuickSort)",
        "9. Casos de borde (excepciones controladas)",
    };

    private const int PedidosDemo = 30;
    private const int TamanoLote = 10_000;

    private readonly ContextoAplicacion _contexto;
    private readonly IConsola _consola;
    private readonly bool _pausar;
    private readonly MenuCasosBorde _casosBorde;

    /// <summary>Prepara la demostracion.</summary>
    /// <param name="contexto">Servicios (recien creados).</param>
    /// <param name="consola">Consola.</param>
    /// <param name="pausar">Si es <c>true</c>, pausa antes de cada seccion.</param>
    public GuionDemostracion(ContextoAplicacion contexto, IConsola consola, bool pausar)
    {
        _contexto = contexto ?? throw new ArgumentNullException(nameof(contexto));
        _consola = consola ?? throw new ArgumentNullException(nameof(consola));
        _pausar = pausar;
        _casosBorde = new MenuCasosBorde(contexto, consola, new LectorEntrada(consola));
    }

    /// <summary>Ejecuta el guion completo.</summary>
    public void Ejecutar()
    {
        _consola.EscribirColor($"=== DEMOSTRACION - Logistica de envios (semilla {_contexto.Semilla}, buffer {_contexto.DescripcionBuffer}) ===", ColorMensaje.Titulo);
        Action[] secciones = { Recepcion, Procesar, DespacharYDeshacer, BuscarGuia, AsignarCarga, Ruta, Recorrido, OrdenarLote, _casosBorde.EjecutarTodos };
        for (int i = 0; i < secciones.Length; i++)
        {
            Seccion(TitulosSecciones[i], secciones[i]);
        }

        _consola.EscribirLinea();
        _consola.EscribirColor("=== Fin de la demostracion ===", ColorMensaje.Titulo);
    }

    private void Seccion(string titulo, Action accion)
    {
        _consola.EscribirLinea();
        _consola.EscribirColor($"--- {titulo} ---", ColorMensaje.Titulo);
        if (_pausar)
        {
            _consola.Pausar();
        }

        try
        {
            accion();
        }
        catch (InvalidOperationException ex)
        {
            _consola.EscribirColor($"[{ex.GetType().Name}] {ex.Message}", ColorMensaje.Error);
        }
    }

    private void Recepcion()
    {
        Pedido[] pedidos = _contexto.Generador.GenerarPedidos(PedidosDemo, _contexto.Clientes.Todos());
        foreach (Pedido pedido in pedidos)
        {
            _contexto.Registro.Registrar(pedido);
        }

        _consola.EscribirLinea($"Se generaron y registraron {pedidos.Length} pedidos (sus guias tambien entraron al catalogo). Los primeros 5, en orden de llegada:");
        for (int i = 0; i < 5; i++)
        {
            _consola.EscribirLinea($"  {Presentador.Pedido(pedidos[i])}");
        }

        Presentador.EstadoDespacho(_consola, _contexto);
    }

    private void Procesar()
    {
        int procesados = _contexto.Despacho.ProcesarRecepcion();
        _consola.EscribirColor($"{procesados} pedidos pasaron del buffer FIFO a la cola de prioridad (Express primero, luego por fecha y folio).", ColorMensaje.Exito);
        Presentador.EstadoDespacho(_consola, _contexto);
    }

    private void DespacharYDeshacer()
    {
        for (int i = 0; i < 3; i++)
        {
            var operacion = new OperacionDespachar(_contexto.Despacho);
            _contexto.Auditoria.Ejecutar(operacion);
            _consola.EscribirLinea($"  Despachado: {Presentador.Pedido(operacion.PedidoDespachado!)}");
        }

        IOperacionRevertible deshecha = _contexto.Auditoria.Deshacer();
        _consola.EscribirColor($"Deshacer (cima de la pila): {deshecha.Descripcion}", ColorMensaje.Exito);
        _consola.EscribirLinea($"El pedido volvio al frente de la cola: {Presentador.Pedido(_contexto.Despacho.VerSiguiente())}");
        _consola.EscribirLinea($"Pila de deshacer: {_contexto.Auditoria.CantidadDeshacer} operacion(es); para rehacer: {_contexto.Auditoria.CantidadRehacer}.");
    }

    private void BuscarGuia()
    {
        Paquete[] registro = _contexto.Catalogo.ListarEnOrdenDeRegistro();
        string guia = registro[^1].NumeroGuia; // la ultima registrada: peor caso de la busqueda secuencial
        _consola.EscribirLinea($"Se busca {guia} (la ultima registrada: peor caso para la busqueda secuencial).");
        Presentador.CompararBusquedas(_consola, _contexto.Catalogo, guia);
    }

    private void AsignarCarga()
    {
        Presentador.ResultadoAsignacion(_consola, _contexto.Asignacion.AsignarPendientes());
        Presentador.Flota(_consola, _contexto.Flota);
    }

    private void Ruta() => Presentador.Ruta(_consola, _contexto.Ruteo.CalcularRuta("ALM-01", "DOM-07", conTraza: true));

    private void Recorrido()
    {
        Vehiculo? masCargado = null;
        foreach (Vehiculo vehiculo in _contexto.Flota)
        {
            if (masCargado is null || vehiculo.CantidadPedidos > masCargado.CantidadPedidos)
            {
                masCargado = vehiculo;
            }
        }

        if (masCargado is null || masCargado.CantidadPedidos == 0)
        {
            _consola.EscribirColor("Ningun vehiculo tiene carga.", ColorMensaje.Aviso);
            return;
        }

        _consola.EscribirLinea($"Vehiculo con mas pedidos: {masCargado}");
        _consola.EscribirColor(_contexto.Ruteo.PlanificarRecorrido(masCargado).FormatearRecorrido(), ColorMensaje.Exito);
    }

    private void OrdenarLote()
    {
        Paquete[] lote = _contexto.Generador.GenerarLote(TamanoLote);
        long inicio = Stopwatch.GetTimestamp();
        Paquete[] ordenado = ServicioOrdenamientoLotes.Ordenar(lote, CriterioOrden.Peso, AlgoritmoOrden.QuickSort);
        long fin = Stopwatch.GetTimestamp();
        _consola.EscribirColor($"{TamanoLote:N0} paquetes ordenados por peso con QuickSort en {Formato.Milisegundos(inicio, fin)}. Los primeros 15:", ColorMensaje.Exito);
        Presentador.PrimerosPaquetes(_consola, ordenado, 15);
        int express = 0;
        foreach (Paquete paquete in lote)
        {
            express += paquete.Prioridad == Prioridad.Express ? 1 : 0;
        }

        _consola.EscribirLinea($"(El lote tiene {express:N0} paquetes Express, ~30%.)");
    }
}
