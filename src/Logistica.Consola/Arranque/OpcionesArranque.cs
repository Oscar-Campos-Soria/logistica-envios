using System.Globalization;

namespace Logistica.Consola.Arranque;

/// <summary>Opciones de linea de comandos: <c>--demo</c>, <c>--sin-pausa</c> y <c>--semilla N</c>.</summary>
/// <param name="Demo">Ejecutar la demostracion automatica en lugar del menu.</param>
/// <param name="SinPausa">No pausar entre secciones de la demostracion.</param>
/// <param name="Semilla">Semilla del generador de datos.</param>
public sealed record OpcionesArranque(bool Demo, bool SinPausa, int Semilla)
{
    /// <summary>Texto de ayuda.</summary>
    public const string Uso = "Uso: Logistica.Consola [--demo [--sin-pausa]] [--semilla N]";

    /// <summary>Interpreta los argumentos.</summary>
    /// <param name="args">Argumentos de la linea de comandos.</param>
    /// <param name="opciones">Opciones leidas; indefinidas si devuelve <c>false</c>.</param>
    /// <param name="error">Motivo del error; vacio si devuelve <c>true</c>.</param>
    /// <returns><c>true</c> si los argumentos son validos.</returns>
    public static bool IntentarLeer(string[] args, out OpcionesArranque opciones, out string error)
    {
        ArgumentNullException.ThrowIfNull(args);
        bool demo = false;
        bool sinPausa = false;
        int semilla = ContextoAplicacion.SemillaPorDefecto;
        opciones = new OpcionesArranque(false, false, semilla);
        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--demo":
                    demo = true;
                    break;
                case "--sin-pausa":
                    sinPausa = true;
                    break;
                case "--semilla" when IntentarLeerEntero(args, i + 1, out semilla):
                    i++;
                    break;
                case "--semilla":
                    error = "--semilla necesita un numero entero.";
                    return false;
                default:
                    error = $"Argumento desconocido: {args[i]}";
                    return false;
            }
        }

        if (sinPausa && !demo)
        {
            error = "--sin-pausa solo tiene sentido con --demo.";
            return false;
        }

        opciones = new OpcionesArranque(demo, sinPausa, semilla);
        error = string.Empty;
        return true;
    }

    private static bool IntentarLeerEntero(string[] args, int indice, out int valor)
    {
        valor = 0;
        return indice < args.Length && int.TryParse(args[indice], NumberStyles.Integer, CultureInfo.InvariantCulture, out valor);
    }
}
