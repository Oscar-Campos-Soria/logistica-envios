using System.Globalization;

namespace Logistica.Benchmark.Infraestructura;

/// <summary>Opciones de linea de comandos del banco de pruebas.</summary>
/// <param name="Escenario">todos, ordenamiento, busqueda, cola o dijkstra.</param>
/// <param name="Repeticiones">Repeticiones medidas por caso.</param>
/// <param name="Rapido">Tamanos chicos (1,000 / 2,000 / 5,000) para pruebas y CI.</param>
/// <param name="Semilla">Semilla de los datos.</param>
/// <param name="Salida">Directorio de salida; <c>null</c> = benchmark/resultados del repositorio.</param>
public sealed record OpcionesBenchmark(string Escenario, int Repeticiones, bool Rapido, int Semilla, string? Salida)
{
    /// <summary>Escenarios validos.</summary>
    public static readonly string[] EscenariosValidos = { "todos", "ordenamiento", "busqueda", "cola", "dijkstra" };

    /// <summary>Repeticiones por defecto.</summary>
    public const int RepeticionesPorDefecto = 7;

    /// <summary>Semilla por defecto.</summary>
    public const int SemillaPorDefecto = 20261129;

    /// <summary>Texto de ayuda.</summary>
    public const string Uso = "Uso: Logistica.Benchmark [--escenario todos|ordenamiento|busqueda|cola|dijkstra] [--repeticiones N] [--rapido] [--semilla N] [--salida DIR]";

    /// <summary>Tamanos n de los escenarios de ordenamiento, busqueda y cola.</summary>
    public int[] Tamanos => Rapido ? new[] { 1_000, 2_000, 5_000 } : new[] { 10_000, 50_000, 100_000 };

    /// <summary>Numero de vertices de los grafos de Dijkstra.</summary>
    public int[] Vertices => Rapido ? new[] { 1_000, 2_000, 5_000 } : new[] { 1_000, 5_000, 10_000, 50_000 };

    /// <summary>Hasta este n se miden las lineas base O(n^2) (el penultimo tamano); por encima se omiten.</summary>
    public int LimiteCuadratico => Tamanos[^2];

    /// <summary>Indica si el escenario dado debe correr.</summary>
    /// <param name="nombre">Nombre del escenario.</param>
    /// <returns><c>true</c> si se pidio ese escenario o todos.</returns>
    public bool Incluye(string nombre) => Escenario == "todos" || Escenario == nombre;

    /// <summary>Interpreta los argumentos.</summary>
    /// <param name="args">Argumentos.</param>
    /// <param name="opciones">Opciones leidas.</param>
    /// <param name="error">Motivo del error; vacio si son validos.</param>
    /// <returns><c>true</c> si son validos.</returns>
    public static bool IntentarLeer(string[] args, out OpcionesBenchmark opciones, out string error)
    {
        ArgumentNullException.ThrowIfNull(args);
        string escenario = "todos";
        int repeticiones = RepeticionesPorDefecto;
        int semilla = SemillaPorDefecto;
        bool rapido = false;
        string? salida = null;
        opciones = new OpcionesBenchmark(escenario, repeticiones, rapido, semilla, salida);
        for (int i = 0; i < args.Length; i++)
        {
            string? valor = i + 1 < args.Length ? args[i + 1] : null;
            switch (args[i])
            {
                case "--rapido":
                    rapido = true;
                    continue;
                case "--escenario" when valor is not null && Array.IndexOf(EscenariosValidos, valor) >= 0:
                    escenario = valor;
                    break;
                case "--repeticiones" when valor is not null && int.TryParse(valor, NumberStyles.Integer, CultureInfo.InvariantCulture, out repeticiones) && repeticiones >= 1:
                    break;
                case "--semilla" when valor is not null && int.TryParse(valor, NumberStyles.Integer, CultureInfo.InvariantCulture, out semilla):
                    break;
                case "--salida" when !string.IsNullOrWhiteSpace(valor):
                    salida = valor;
                    break;
                default:
                    error = $"Argumento invalido o incompleto: {args[i]}";
                    return false;
            }

            i++; // se consumio el valor
        }

        opciones = new OpcionesBenchmark(escenario, repeticiones, rapido, semilla, salida);
        error = string.Empty;
        return true;
    }
}
