using System.Reflection;
using System.Runtime.Loader;

namespace Logistica.Consola.Diagramas;

/// <summary>
/// Carga <c>Logistica.Web.dll</c> SOLO para leer sus tipos por reflexion (diagrama de clases de la capa web), en un
/// contexto de carga propio y descargable. La consola no referencia al proyecto web: las dependencias de ASP.NET Core se
/// resuelven desde el marco compartido Microsoft.AspNetCore.App instalado junto al runtime de .NET.
/// </summary>
internal sealed class CargadorEnsambladoWeb : IDisposable
{
    private const string NombreDll = "Logistica.Web.dll";

    private readonly AssemblyLoadContext _contexto = new("diagrama-web", isCollectible: true);
    private readonly string _directorioWeb;
    private readonly string _directorioAspNet;

    public CargadorEnsambladoWeb()
    {
        string ruta = BuscarDll();
        _directorioWeb = Path.GetDirectoryName(ruta)!;
        _directorioAspNet = DirectorioAspNet();
        _contexto.Resolving += Resolver;
        Ensamblado = _contexto.LoadFromAssemblyPath(ruta);
    }

    public Assembly Ensamblado { get; }

    public void Dispose()
    {
        _contexto.Resolving -= Resolver;
        _contexto.Unload();
    }

    /// <summary>
    /// El ensamblado web junto a la aplicacion (asi ocurre en las pruebas) o, si no, el compilado mas reciente en
    /// src/Logistica.Web/bin de la raiz del repositorio.
    /// </summary>
    private static string BuscarDll()
    {
        string junto = Path.Combine(AppContext.BaseDirectory, NombreDll);
        if (File.Exists(junto))
        {
            return junto;
        }

        string? mejor = null;
        for (DirectoryInfo? dir = new(AppContext.BaseDirectory); dir is not null && mejor is null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Logistica.slnx")))
            {
                foreach (string configuracion in new[] { "Release", "Debug" })
                {
                    string candidata = Path.Combine(dir.FullName, "src", "Logistica.Web", "bin", configuracion, "net10.0", NombreDll);
                    bool masReciente = mejor is null || File.GetLastWriteTimeUtc(candidata) > File.GetLastWriteTimeUtc(mejor);
                    mejor = File.Exists(candidata) && masReciente ? candidata : mejor;
                }

                break;
            }
        }

        return mejor ?? throw new FileNotFoundException($"No se encontro {NombreDll}: compile la solucion (dotnet build Logistica.slnx) antes de exportar los diagramas.");
    }

    /// <summary>shared/Microsoft.AspNetCore.App/&lt;version&gt; junto a shared/Microsoft.NETCore.App/&lt;version&gt; del runtime actual.</summary>
    private static string DirectorioAspNet()
    {
        string netCore = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
        string compartido = Path.GetDirectoryName(Path.GetDirectoryName(netCore)!)!;
        return Path.Combine(compartido, "Microsoft.AspNetCore.App", Path.GetFileName(netCore));
    }

    private Assembly? Resolver(AssemblyLoadContext contexto, AssemblyName nombre)
    {
        foreach (string directorio in new[] { _directorioWeb, _directorioAspNet })
        {
            string ruta = Path.Combine(directorio, nombre.Name + ".dll");
            if (File.Exists(ruta))
            {
                return contexto.LoadFromAssemblyPath(ruta);
            }
        }

        return null;
    }
}
