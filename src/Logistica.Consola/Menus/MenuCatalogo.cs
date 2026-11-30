using Logistica.Consola.EntradaSalida;
using Logistica.Dominio.Entidades;

namespace Logistica.Consola.Menus;

/// <summary>Catalogo de guias del almacen: tabla hash, busqueda secuencial y arbol AVL.</summary>
public sealed class MenuCatalogo : MenuBase
{
    /// <summary>Paquetes por pagina en el listado.</summary>
    public const int TamanoPagina = 20;

    /// <summary>Crea el menu.</summary>
    /// <param name="contexto">Servicios.</param>
    /// <param name="consola">Consola.</param>
    /// <param name="lector">Lector.</param>
    public MenuCatalogo(ContextoAplicacion contexto, IConsola consola, LectorEntrada lector)
        : base(contexto, consola, lector)
    {
    }

    /// <inheritdoc/>
    public override string Titulo => "Catalogo de guias (almacen)";

    /// <inheritdoc/>
    protected override (string Texto, Action Accion)[] Opciones() => new (string, Action)[]
    {
        ("Buscar guia (tabla hash vs secuencial)", Buscar),
        ("Listar ordenado por guia (AVL, de 20 en 20)", Listar),
        ("Buscar rango de guias (AVL)", Rango),
        ("Metricas de los indices (tabla hash y altura del AVL)", () => Presentador.Metricas(Consola, Contexto.Catalogo.ObtenerMetricas())),
    };

    private void Buscar() => Presentador.CompararBusquedas(Consola, Contexto.Catalogo, Lector.LeerTexto("Numero de guia (p. ej. GUIA-000001)", 15));

    private void Listar()
    {
        Paquete[] ordenados = Contexto.Catalogo.ListarOrdenado();
        if (ordenados.Length == 0)
        {
            Consola.EscribirColor("El catalogo esta vacio.", ColorMensaje.Aviso);
            return;
        }

        int paginas = (ordenados.Length + TamanoPagina - 1) / TamanoPagina;
        for (int pagina = 0; pagina < paginas; pagina++)
        {
            Consola.EscribirColor($"Pagina {pagina + 1} de {paginas}", ColorMensaje.Titulo);
            int inicio = pagina * TamanoPagina;
            for (int i = inicio; i < ordenados.Length && i < inicio + TamanoPagina; i++)
            {
                Consola.EscribirLinea($"  {i + 1,4}. {ordenados[i]}");
            }

            if (pagina < paginas - 1 && Lector.LeerTexto("Enter = siguiente pagina, q = terminar", 1, permitirVacio: true).ToLowerInvariant() == "q")
            {
                return;
            }
        }
    }

    private void Rango()
    {
        string desde = Lector.LeerTexto("Guia inicial", 15);
        string hasta = Lector.LeerTexto("Guia final", 15);
        Paquete[] rango = Contexto.Catalogo.BuscarRango(desde, hasta);
        Consola.EscribirColor($"{rango.Length} paquete(s) entre {desde} y {hasta}:", rango.Length == 0 ? ColorMensaje.Aviso : ColorMensaje.Exito);
        Presentador.PrimerosPaquetes(Consola, rango, int.MaxValue);
    }
}
