using System.Globalization;
using Logistica.Benchmark.Infraestructura;

namespace Logistica.Benchmark.Escenarios;

/// <summary>Lo que comparten los escenarios: opciones, consola de progreso y directorio de salida.</summary>
/// <param name="Opciones">Opciones de la corrida.</param>
/// <param name="Progreso">Donde se imprime el avance.</param>
/// <param name="DirectorioSalida">Donde se escriben los CSV.</param>
public sealed record ContextoBanco(OpcionesBenchmark Opciones, TextWriter Progreso, string DirectorioSalida)
{
    /// <summary>Repeticiones para las lineas base cuadraticas (como mucho 3, para no alargar la corrida).</summary>
    public int RepeticionesCuadraticas => Math.Min(Opciones.Repeticiones, 3);

    /// <summary>Imprime una linea de avance.</summary>
    /// <param name="escenario">Escenario.</param>
    /// <param name="caso">Descripcion del caso.</param>
    /// <param name="medicion">Medicion obtenida.</param>
    public void Informar(string escenario, string caso, Medicion medicion) =>
        Progreso.WriteLine(string.Create(CultureInfo.InvariantCulture, $"  [{escenario}] {caso,-58} mediana {medicion.MedianaMs,10:0.000} ms  cpu {medicion.CpuMedianaMs,10:0.000} ms  (R={medicion.Repeticiones})"));

    /// <summary>Imprime una linea de caso omitido.</summary>
    /// <param name="escenario">Escenario.</param>
    /// <param name="caso">Caso.</param>
    /// <param name="motivo">Motivo.</param>
    public void InformarOmitido(string escenario, string caso, string motivo) =>
        Progreso.WriteLine($"  [{escenario}] {caso,-58} omitido: {motivo}");

    /// <summary>Ruta de un archivo en el directorio de salida.</summary>
    /// <param name="archivo">Nombre del archivo.</param>
    /// <returns>Ruta completa.</returns>
    public string Ruta(string archivo) => Path.Combine(DirectorioSalida, archivo);
}
