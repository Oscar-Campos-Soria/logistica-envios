using System.Diagnostics;

namespace Logistica.Benchmark.Infraestructura;

/// <summary>
/// Protocolo de medicion: 1 corrida de CALENTAMIENTO sin medir (compila con JIT, llena caches), y despues R repeticiones.
/// Antes de CADA repeticion se preparan los datos (fuera del tramo medido) y se fuerza una recoleccion de basura completa
/// (<c>GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();</c>) para que la basura de una repeticion no la pague
/// la siguiente. Se mide el tiempo de pared (<see cref="Stopwatch"/>) y el tiempo de CPU del proceso
/// (<see cref="Process.TotalProcessorTime"/>, refrescado con <see cref="Process.Refresh"/>).
/// </summary>
public static class Medidor
{
    /// <summary>Mide un caso.</summary>
    /// <param name="repeticiones">Repeticiones a medir (al menos 1).</param>
    /// <param name="preparar">Prepara los datos de entrada; se llama antes de cada corrida y NO se mide.</param>
    /// <param name="ejecutar">Lo que se mide.</param>
    /// <param name="calentar">Corrida de calentamiento; si es <c>null</c> se usa <paramref name="ejecutar"/>.</param>
    /// <returns>La medicion.</returns>
    public static Medicion Medir(int repeticiones, Action preparar, Action ejecutar, Action? calentar = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(repeticiones, 1);
        ArgumentNullException.ThrowIfNull(preparar);
        ArgumentNullException.ThrowIfNull(ejecutar);

        preparar();
        (calentar ?? ejecutar)();

        var pared = new double[repeticiones];
        var cpu = new double[repeticiones];
        using Process proceso = Process.GetCurrentProcess();
        for (int r = 0; r < repeticiones; r++)
        {
            preparar();
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            proceso.Refresh();
            TimeSpan cpuInicio = proceso.TotalProcessorTime;
            long inicio = Stopwatch.GetTimestamp();
            ejecutar();
            long fin = Stopwatch.GetTimestamp();
            proceso.Refresh();
            TimeSpan cpuFin = proceso.TotalProcessorTime;

            pared[r] = Stopwatch.GetElapsedTime(inicio, fin).TotalMilliseconds;
            cpu[r] = (cpuFin - cpuInicio).TotalMilliseconds;
        }

        return Medicion.Desde(pared, cpu);
    }
}
