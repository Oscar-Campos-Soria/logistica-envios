using System.Globalization;

namespace Logistica.Consola.Arranque;

/// <summary>Opciones de linea de comandos: <c>--demo</c>, <c>--sin-pausa</c> y <c>--semilla N</c>.</summary>
/// <param name="Demo">Ejecutar la demostracion automatica en lugar del menu.</param>
/// <param name="SinPausa">No pausar entre secciones de la demostracion.</param>
/// <param name="Semilla">Semilla del generador de datos.</param>
/// <param name="DirectorioDiagramas">Si no es <c>null</c>, solo se exportan los diagramas DOT del reporte a ese directorio.</param>
public sealed record OpcionesArranque(bool Demo, bool SinPausa, int Semilla, string? DirectorioDiagramas = null)
{
    /// <summary>Texto de ayuda (la opcion <c>--exportar-diagramas &lt;dir&gt;</c> es interna del reporte y no se anuncia).</summary>
    public const string Uso = "Uso: Logistica.Consola [--demo [--sin-pausa]] [--semilla N]";

    /// <summary>Interpreta los argumentos de la linea de comandos.</summary>
    /// <param name="args">Argumentos de la linea de comandos.</param>
    /// <param name="opciones">Opciones leidas; indefinidas si devuelve <c>false</c>.</param>
    /// <param name="error">Motivo del error; vacio si devuelve <c>true</c>.</param>
    /// <returns><c>true</c> si los argumentos son validos.</returns>
    public static bool IntentarLeer(string[] args, out OpcionesArranque opciones, out string error)
    {
        ArgumentNullException.ThrowIfNull(args);
        var leidas = new OpcionesArranque(false, false, ContextoAplicacion.SemillaPorDefecto);
        opciones = leidas;
        for (int i = 0; i < args.Length; i++)
        {
            if (!IntentarLeerArgumento(args, ref i, ref leidas, out error))
            {
                return false;
            }
        }

        error = leidas.SinPausa && !leidas.Demo ? "--sin-pausa solo tiene sentido con --demo."
            : leidas.DirectorioDiagramas is not null && leidas.Demo ? "--exportar-diagramas no se combina con --demo."
            : string.Empty;
        opciones = leidas;
        return error.Length == 0;
    }

    private static bool IntentarLeerArgumento(string[] args, ref int i, ref OpcionesArranque leidas, out string error)
    {
        error = string.Empty;
        switch (args[i])
        {
            case "--demo":
                leidas = leidas with { Demo = true };
                return true;
            case "--sin-pausa":
                leidas = leidas with { SinPausa = true };
                return true;
            case "--semilla" when IntentarLeerEntero(args, i + 1, out int semilla):
                leidas = leidas with { Semilla = semilla };
                i++;
                return true;
            case "--semilla":
                error = "--semilla necesita un numero entero.";
                return false;
            case "--exportar-diagramas" when i + 1 < args.Length && !args[i + 1].StartsWith("--", StringComparison.Ordinal):
                leidas = leidas with { DirectorioDiagramas = args[++i] };
                return true;
            case "--exportar-diagramas":
                error = "--exportar-diagramas necesita un directorio.";
                return false;
            default:
                error = $"Argumento desconocido: {args[i]}";
                return false;
        }
    }

    private static bool IntentarLeerEntero(string[] args, int indice, out int valor)
    {
        valor = 0;
        return indice < args.Length && int.TryParse(args[indice], NumberStyles.Integer, CultureInfo.InvariantCulture, out valor);
    }
}
