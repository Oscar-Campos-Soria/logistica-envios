using Logistica.Consola.EntradaSalida;
using Logistica.Dominio.Entidades;
using Logistica.Servicios.Ruteo;

namespace Logistica.Consola.Menus;

/// <summary>Red logistica (grafo) y rutas (Dijkstra, vecino mas cercano).</summary>
public sealed class MenuRutas : MenuBase
{
    /// <summary>Crea el menu.</summary>
    /// <param name="contexto">Servicios.</param>
    /// <param name="consola">Consola.</param>
    /// <param name="lector">Lector.</param>
    public MenuRutas(ContextoAplicacion contexto, IConsola consola, LectorEntrada lector)
        : base(contexto, consola, lector)
    {
    }

    /// <inheritdoc/>
    public override string Titulo => "Red y rutas";

    /// <inheritdoc/>
    protected override (string Texto, Action Accion)[] Opciones() => new (string, Action)[]
    {
        ("Mostrar los nodos de la red", Nodos),
        ("Matriz de adyacencia de los nodos que no son domicilio", () => Consola.EscribirLinea(Contexto.Red.FormatearMatrizAdyacencia(RedEjemplo.CodigosNoDomicilio))),
        ("Calcular ruta minima (Dijkstra, con traza opcional)", Ruta),
        ("Planificar el recorrido de un vehiculo con sus pedidos cargados", Recorrido),
    };

    private void Nodos()
    {
        foreach (NodoDistribucion nodo in Contexto.Red.Nodos())
        {
            Consola.EscribirLinea($"  {nodo.Codigo,-7} {nodo.Tipo,-15} CP {nodo.CodigoPostal}  {nodo.Nombre}");
        }

        Consola.EscribirLinea($"{Contexto.Red.CantidadNodos} nodos, {Contexto.Red.CantidadAristas} aristas dirigidas.");
    }

    private void Ruta()
    {
        string origen = Lector.LeerTexto("Codigo de origen (p. ej. ALM-01)", 10).ToUpperInvariant();
        string destino = Lector.LeerTexto("Codigo de destino (p. ej. DOM-07)", 10).ToUpperInvariant();
        bool traza = Lector.LeerSiNo("Mostrar la traza de Dijkstra");
        Presentador.Ruta(Consola, Contexto.Ruteo.CalcularRuta(origen, destino, traza));
    }

    private void Recorrido()
    {
        Presentador.Flota(Consola, Contexto.Flota);
        Vehiculo vehiculo = Contexto.Flota[Lector.LeerEntero("Vehiculo", 1, Contexto.Flota.Length) - 1];
        if (vehiculo.CantidadPedidos == 0)
        {
            Consola.EscribirColor($"El vehiculo {vehiculo.Placa} no tiene pedidos cargados (use Flota y carga -> Asignar).", ColorMensaje.Aviso);
            return;
        }

        Consola.EscribirColor(Contexto.Ruteo.PlanificarRecorrido(vehiculo).FormatearRecorrido(), ColorMensaje.Exito);
    }
}
