using System.Diagnostics;
using Logistica.Benchmark.Escenarios;
using Logistica.Benchmark.Infraestructura;
using Logistica.Servicios.Comun;

namespace Logistica.Benchmark;

/// <summary>Punto de entrada del banco de pruebas (probado en proceso desde las pruebas con --rapido y --salida).</summary>
public static class Banco
{
    /// <summary>Ejecuta los escenarios pedidos y escribe los CSV y entorno.txt.</summary>
    /// <param name="args">Argumentos de la linea de comandos.</param>
    /// <param name="consola">Donde se imprime el avance.</param>
    /// <returns>0 si termino bien; 2 si los argumentos son invalidos.</returns>
    public static int Ejecutar(string[] args, TextWriter consola)
    {
        ArgumentNullException.ThrowIfNull(consola);
        if (!OpcionesBenchmark.IntentarLeer(args, out OpcionesBenchmark opciones, out string error))
        {
            consola.WriteLine(error);
            consola.WriteLine(OpcionesBenchmark.Uso);
            return 2;
        }

        AvisarSiEsDebug(consola);
        string directorio = opciones.Salida ?? DirectorioResultadosDelRepositorio();
        Directory.CreateDirectory(directorio);
        DateTime fecha = RelojSistema.Instancia.Ahora;
        long inicio = Stopwatch.GetTimestamp();
        consola.WriteLine($"Banco de pruebas | configuracion {Entorno.Configuracion} | {Entorno.ModeloCpu} | escenario {opciones.Escenario} | R={opciones.Repeticiones} | {(opciones.Rapido ? "rapido" : "completo")} | salida {directorio}");

        var contexto = new ContextoBanco(opciones, consola, directorio);
        EjecutarEscenarios(opciones, contexto);
        TimeSpan duracion = Stopwatch.GetElapsedTime(inicio);
        File.WriteAllText(contexto.Ruta("entorno.txt"), Entorno.Describir(opciones.Semilla, fecha, duracion, string.Join(" ", args)));
        consola.WriteLine($"Listo en {duracion.TotalSeconds:0.0} s. Resultados en {directorio}");
        return 0;
    }

    private static void AvisarSiEsDebug(TextWriter consola)
    {
        if (!Entorno.EsDebug)
        {
            return;
        }

        consola.WriteLine("****************************************************************************");
        consola.WriteLine("*  AVISO: el banco se compilo en DEBUG. El JIT no optimiza y los tiempos    *");
        consola.WriteLine("*  NO son validos para el reporte. Ejecute con:  dotnet run -c Release ...  *");
        consola.WriteLine("****************************************************************************");
    }

    private static void EjecutarEscenarios(OpcionesBenchmark opciones, ContextoBanco contexto)
    {
        if (opciones.Incluye("ordenamiento"))
        {
            new EscenarioOrdenamiento(contexto).Ejecutar();
        }

        if (opciones.Incluye("busqueda"))
        {
            new EscenarioBusqueda(contexto).Ejecutar();
        }

        if (opciones.Incluye("cola"))
        {
            new EscenarioColaPrioridad(contexto).Ejecutar();
        }

        if (opciones.Incluye("dijkstra"))
        {
            new EscenarioDijkstra(contexto).Ejecutar();
        }
    }

    /// <summary>benchmark/resultados del repositorio (busca Logistica.slnx hacia arriba); si no lo encuentra, el directorio actual.</summary>
    /// <returns>La ruta.</returns>
    public static string DirectorioResultadosDelRepositorio()
    {
        for (DirectoryInfo? dir = new(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Logistica.slnx")))
            {
                return Path.Combine(dir.FullName, "benchmark", "resultados");
            }
        }

        return Path.Combine(Directory.GetCurrentDirectory(), "benchmark", "resultados");
    }
}
