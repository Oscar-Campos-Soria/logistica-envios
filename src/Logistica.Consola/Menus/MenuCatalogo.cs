using System.Globalization;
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

    /// <summary>Maximo de claves de la traza del AVL.</summary>
    public const int MaximoClavesTraza = 15;

    /// <inheritdoc/>
    public override string Titulo => "Catalogo de guias (almacen)";

    /// <inheritdoc/>
    protected override (string Texto, Action Accion)[] Opciones() => new (string, Action)[]
    {
        ("Buscar guia (tabla hash vs secuencial)", Buscar),
        ("Listar ordenado por guia (AVL, de 20 en 20)", Listar),
        ("Buscar rango de guias (AVL)", Rango),
        ("Metricas de los indices (tabla hash y altura del AVL)", () => Presentador.Metricas(Consola, Contexto.Catalogo.Metricas())),
        ("Traza de insercion en el AVL (rotaciones y dibujo)", () => PresentadorTrazas.TrazaAvl(Consola, LeerClavesAvl())),
        ("Ver cubetas de la tabla hash (traza con colisiones y rehash)", () => PresentadorTrazas.TrazaHash(Consola)),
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

    /// <summary>Hasta <see cref="MaximoClavesTraza"/> enteros distintos separados por coma; Enter = claves por defecto.</summary>
    private int[] LeerClavesAvl()
    {
        while (true)
        {
            string texto = Lector.LeerTexto(
                $"Claves enteras separadas por coma, hasta {MaximoClavesTraza} (Enter = {string.Join(",", PresentadorTrazas.ClavesAvlPorDefecto)})",
                200,
                permitirVacio: true);
            if (texto.Length == 0)
            {
                return PresentadorTrazas.ClavesAvlPorDefecto;
            }

            if (IntentarConvertirClaves(texto, out int[] claves, out string error))
            {
                return claves;
            }

            Consola.EscribirColor(error, ColorMensaje.Aviso);
        }
    }

    private static bool IntentarConvertirClaves(string texto, out int[] claves, out string error)
    {
        string[] partes = texto.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        claves = new int[partes.Length];
        error = partes.Length == 0 ? "Escriba al menos una clave."
            : partes.Length > MaximoClavesTraza ? $"A lo mas {MaximoClavesTraza} claves."
            : string.Empty;
        for (int i = 0; i < partes.Length && error.Length == 0; i++)
        {
            if (!int.TryParse(partes[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out claves[i]))
            {
                error = $"'{partes[i]}' no es un entero.";
            }
            else if (Array.IndexOf(claves, claves[i], 0, i) >= 0)
            {
                error = $"La clave {claves[i]} esta repetida.";
            }
        }

        return error.Length == 0;
    }
}
