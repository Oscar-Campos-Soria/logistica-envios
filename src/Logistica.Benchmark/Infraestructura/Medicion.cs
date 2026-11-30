namespace Logistica.Benchmark.Infraestructura;

/// <summary>Resultado de medir un caso: estadisticas de tiempo de pared y la mediana del tiempo de CPU, en ms.</summary>
/// <param name="Repeticiones">Repeticiones medidas (sin contar el calentamiento).</param>
/// <param name="MedianaMs">Mediana del tiempo de pared.</param>
/// <param name="MinimoMs">Minimo del tiempo de pared.</param>
/// <param name="MaximoMs">Maximo del tiempo de pared.</param>
/// <param name="DesviacionMs">Desviacion estandar muestral del tiempo de pared.</param>
/// <param name="CpuMedianaMs">Mediana del tiempo de CPU del proceso.</param>
public readonly record struct Medicion(int Repeticiones, double MedianaMs, double MinimoMs, double MaximoMs, double DesviacionMs, double CpuMedianaMs)
{
    /// <summary>Calcula las estadisticas de las series medidas.</summary>
    /// <param name="paredMs">Tiempos de pared.</param>
    /// <param name="cpuMs">Tiempos de CPU.</param>
    /// <returns>La medicion.</returns>
    public static Medicion Desde(double[] paredMs, double[] cpuMs) => new(
        paredMs.Length,
        Estadistica.Mediana(paredMs),
        Estadistica.Minimo(paredMs),
        Estadistica.Maximo(paredMs),
        Estadistica.DesviacionEstandar(paredMs),
        Estadistica.Mediana(cpuMs));
}
