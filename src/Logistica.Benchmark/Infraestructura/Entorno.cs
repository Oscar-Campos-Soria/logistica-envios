using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;

namespace Logistica.Benchmark.Infraestructura;

/// <summary>Datos del equipo y de la compilacion, para poder reproducir e interpretar las mediciones.</summary>
public static class Entorno
{
    /// <summary>Configuracion con la que se compilo el banco ("Release", "Debug" o "desconocida").</summary>
    public static string Configuracion =>
        typeof(Entorno).Assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()?.Configuration ?? "desconocida";

    /// <summary>Indica si se compilo en Debug (mediciones NO validas: sin optimizaciones del JIT).</summary>
    public static bool EsDebug => string.Equals(Configuracion, "Debug", StringComparison.OrdinalIgnoreCase);

    /// <summary>Modelo de CPU leido de /proc/cpuinfo ("model name"), o la arquitectura si no existe.</summary>
    public static string ModeloCpu => LeerCampoLinux("/proc/cpuinfo", "model name") ?? RuntimeInformation.ProcessArchitecture.ToString();

    /// <summary>Memoria RAM total del equipo, de /proc/meminfo o del recolector de basura.</summary>
    public static string MemoriaTotal
    {
        get
        {
            string? kb = LeerCampoLinux("/proc/meminfo", "MemTotal");
            if (kb is not null && long.TryParse(kb.Replace("kB", string.Empty, StringComparison.Ordinal).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out long valor))
            {
                return $"{(valor / 1024.0 / 1024.0).ToString("0.0", CultureInfo.InvariantCulture)} GiB";
            }

            return $"{(GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / 1024.0 / 1024.0 / 1024.0).ToString("0.0", CultureInfo.InvariantCulture)} GiB (segun el GC)";
        }
    }

    /// <summary>Texto de entorno.txt.</summary>
    /// <param name="semilla">Semilla usada.</param>
    /// <param name="fecha">Fecha de inicio de la corrida.</param>
    /// <param name="duracion">Duracion total.</param>
    /// <param name="argumentos">Argumentos de la corrida.</param>
    /// <returns>El texto.</returns>
    public static string Describir(int semilla, DateTime fecha, TimeSpan duracion, string argumentos)
    {
        var texto = new StringBuilder();
        texto.Append("cpu: ").Append(ModeloCpu).Append('\n');
        texto.Append("nucleos_logicos: ").Append(Environment.ProcessorCount.ToString(CultureInfo.InvariantCulture)).Append('\n');
        texto.Append("ram: ").Append(MemoriaTotal).Append('\n');
        texto.Append("so: ").Append(RuntimeInformation.OSDescription).Append('\n');
        texto.Append("dotnet: ").Append(RuntimeInformation.FrameworkDescription).Append('\n');
        texto.Append("gc_servidor: ").Append(System.Runtime.GCSettings.IsServerGC ? "si" : "no").Append('\n');
        texto.Append("configuracion: ").Append(Configuracion).Append('\n');
        texto.Append("semilla: ").Append(semilla.ToString(CultureInfo.InvariantCulture)).Append('\n');
        texto.Append("argumentos: ").Append(argumentos).Append('\n');
        texto.Append("fecha_inicio: ").Append(fecha.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)).Append('\n');
        texto.Append("duracion_total_s: ").Append(duracion.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture)).Append('\n');
        return texto.ToString();
    }

    private static string? LeerCampoLinux(string archivo, string campo)
    {
        if (!File.Exists(archivo))
        {
            return null;
        }

        foreach (string linea in File.ReadLines(archivo))
        {
            if (linea.StartsWith(campo, StringComparison.Ordinal))
            {
                int dosPuntos = linea.IndexOf(':', StringComparison.Ordinal);
                return dosPuntos < 0 ? null : linea[(dosPuntos + 1)..].Trim();
            }
        }

        return null;
    }
}
