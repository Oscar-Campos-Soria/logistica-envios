using System.Diagnostics;
using Logistica.Benchmark.Infraestructura;
using Logistica.Dominio.Entidades;
using Logistica.Estructuras.Busqueda;
using Logistica.Estructuras.NoLineales.Arboles;
using Logistica.Estructuras.NoLineales.Hash;
using Logistica.Estructuras.Ordenamiento;
using Logistica.Servicios.Comun;
using Logistica.Servicios.Simulacion;

namespace Logistica.Benchmark.Escenarios;

/// <summary>
/// Busqueda de guias en un catalogo de n paquetes: 10,000 busquedas de guias existentes elegidas al azar mas 1,000 de
/// guias inexistentes, con TablaHash, ArbolAvl, ArbolBinarioBusqueda simple, BusquedaBinaria (arreglo ordenado) y
/// BusquedaSecuencial. Se reportan ns por busqueda.
/// </summary>
/// <remarks>
/// <para>Arboles con dos ordenes de insercion: guias CONSECUTIVAS (el caso real: las guias se emiten en orden) y en orden
/// ALEATORIO. El ABB simple con consecutivas degenera en lista: construirlo es O(n^2), asi que solo se mide hasta
/// <see cref="OpcionesBenchmark.LimiteCuadratico"/>.</para>
/// <para>Las estructuras O(n) por busqueda (secuencial y ABB degenerado) usan 1/10 de las consultas (1,000 + 100) para
/// no alargar la corrida; ns por busqueda sigue siendo comparable. La construccion NO se mide en las repeticiones: se
/// construye una vez (columna construccion_ms) y se mide solo la tanda de busquedas.</para>
/// <para>Teorico por busqueda: 1 (tabla hash), log2 n (AVL, ABB aleatorio, binaria), n/2 (secuencial, ABB degenerado).
/// comparaciones = comparaciones por busqueda (igualdad en la tabla, orden en el resto).</para>
/// </remarks>
public sealed class EscenarioBusqueda
{
    /// <summary>Nombre del archivo CSV.</summary>
    public const string Archivo = "busqueda.csv";

    /// <summary>Columnas propias del escenario.</summary>
    public static readonly string[] ColumnasExtra = { "consultas", "ns_por_busqueda", "construccion_ms", "altura", "factor_carga", "cadena_maxima", "estado" };

    private const int ConsultasExistentes = 10_000;
    private const int ConsultasInexistentes = 1_000;

    private readonly ContextoBanco _contexto;
    private readonly TablaCsv _tabla = new(ColumnasExtra);
    private int _encontradas; // evita que el JIT descarte las busquedas

    /// <summary>Crea el escenario.</summary>
    /// <param name="contexto">Contexto de la corrida.</param>
    public EscenarioBusqueda(ContextoBanco contexto)
    {
        _contexto = contexto;
    }

    /// <summary>Ejecuta todas las mediciones y escribe el CSV.</summary>
    public void Ejecutar()
    {
        _contexto.Progreso.WriteLine("== Busqueda ==");
        foreach (int n in _contexto.Opciones.Tamanos)
        {
            MedirTamano(n);
        }

        _tabla.Guardar(_contexto.Ruta(Archivo));
        GC.KeepAlive(_encontradas);
    }

    private void MedirTamano(int n)
    {
        int semilla = _contexto.Opciones.Semilla + n;
        Paquete[] consecutivos = new GeneradorDatos(semilla, RelojSistema.Instancia).GenerarLote(n); // GUIA-000001.. en orden
        Paquete[] aleatorios = Barajar(consecutivos, semilla);
        string[] consultas = Consultas(consecutivos, n, semilla, ConsultasExistentes, ConsultasInexistentes);
        string[] consultasCortas = Consultas(consecutivos, n, semilla, ConsultasExistentes / 10, ConsultasInexistentes / 10);
        double log = Math.Log2(n);

        // Tabla hash con la dispersion de produccion (FNV-1a) y el contador como igualdad.
        var igualdad = new ComparadorContador<string>(StringComparer.Ordinal, StringComparer.Ordinal);
        TablaHash<string, Paquete>? tabla = null;
        double construccion = Construir(() =>
        {
            tabla = new TablaHash<string, Paquete>(funcionDispersion: new DispersionFnv1a(), comparadorIgualdad: igualdad);
            foreach (Paquete p in consecutivos)
            {
                tabla.Agregar(p.NumeroGuia, p);
            }
        });
        Medir("TablaHash", "n/a", n, consultas, igualdad, 1, construccion, null, tabla!.FactorCarga, tabla.LongitudMaximaCadena, g => tabla.Contiene(g));

        foreach ((string orden, Paquete[] datos) in new[] { ("consecutivas", consecutivos), ("aleatorias", aleatorios) })
        {
            var cmpAvl = new ComparadorContador<string>(StringComparer.Ordinal);
            ArbolAvl<string, Paquete>? avl = null;
            construccion = Construir(() =>
            {
                avl = new ArbolAvl<string, Paquete>(cmpAvl);
                foreach (Paquete p in datos)
                {
                    avl.Agregar(p.NumeroGuia, p);
                }
            });
            Medir("ArbolAvl", orden, n, consultas, cmpAvl, log, construccion, avl!.Altura, null, null, g => avl.Contiene(g));

            if (orden == "consecutivas" && n > _contexto.Opciones.LimiteCuadratico)
            {
                _tabla.Agregar("busqueda", "ArbolBinarioBusqueda", orden, n, 0, null, null, null, null, null, null, n / 2.0, null, null, null, null, n, null, null, "omitido: O(n^2) al construir");
                _contexto.InformarOmitido("busq", $"ArbolBinarioBusqueda {orden} n={n}", "construir con claves ordenadas es O(n^2)");
                continue;
            }

            var cmpAbb = new ComparadorContador<string>(StringComparer.Ordinal);
            ArbolBinarioBusqueda<string, Paquete>? abb = null;
            construccion = Construir(() =>
            {
                abb = new ArbolBinarioBusqueda<string, Paquete>(cmpAbb);
                foreach (Paquete p in datos)
                {
                    abb.Agregar(p.NumeroGuia, p);
                }
            });
            bool degenerado = orden == "consecutivas";
            Medir("ArbolBinarioBusqueda", orden, n, degenerado ? consultasCortas : consultas, cmpAbb, degenerado ? n / 2.0 : log, construccion, abb!.Altura, null, null, g => abb.Contiene(g));
        }

        // Busqueda binaria sobre el arreglo de guias ordenado (el orden se hace fuera de lo medido).
        string[] guias = new string[n];
        for (int i = 0; i < n; i++)
        {
            guias[i] = consecutivos[i].NumeroGuia;
        }

        var cmpBinaria = new ComparadorContador<string>(StringComparer.Ordinal);
        string[] ordenadas = (string[])guias.Clone();
        construccion = Construir(() => QuickSort.Ordenar(ordenadas, n, StringComparer.Ordinal));
        Medir("BusquedaBinaria", "n/a", n, consultas, cmpBinaria, log, construccion, null, null, null, g => BusquedaBinaria.Buscar(ordenadas, n, g, cmpBinaria) >= 0);

        var cmpSecuencial = new ComparadorContador<string>(StringComparer.Ordinal, StringComparer.Ordinal);
        Medir("BusquedaSecuencial", "n/a", n, consultasCortas, cmpSecuencial, n / 2.0, 0, null, null, null, g => BusquedaSecuencial.Buscar(guias, n, g, cmpSecuencial) >= 0);
    }

    private void Medir(string estructura, string orden, int n, string[] consultas, ComparadorContador<string> contador, double teoricoPorBusqueda,
        double construccionMs, int? altura, double? factorCarga, int? cadenaMaxima, Func<string, bool> buscar)
    {
        void Tanda()
        {
            int encontradas = 0;
            foreach (string guia in consultas)
            {
                if (buscar(guia))
                {
                    encontradas++;
                }
            }

            _encontradas += encontradas;
        }

        Medicion m = Medidor.Medir(
            _contexto.Opciones.Repeticiones,
            preparar: () => { },
            ejecutar: Tanda,
            calentar: () =>
            {
                contador.IniciarConteo();
                Tanda();
                contador.Activo = false;
            });
        double porBusqueda = (double)contador.Comparaciones / consultas.Length;
        double nsPorBusqueda = m.MedianaMs * 1e6 / consultas.Length;
        _tabla.Agregar(
            "busqueda", estructura, orden, n, m.Repeticiones, m.MedianaMs, m.MinimoMs, m.MaximoMs, m.DesviacionMs, m.CpuMedianaMs,
            porBusqueda, teoricoPorBusqueda, porBusqueda / teoricoPorBusqueda,
            consultas.Length, nsPorBusqueda, construccionMs, altura, factorCarga, cadenaMaxima, "medido");
        _contexto.Informar("busq", $"{estructura} {orden} n={n} ({nsPorBusqueda:0} ns/busq.)", m);
    }

    private static double Construir(Action construir)
    {
        long inicio = Stopwatch.GetTimestamp();
        construir();
        return Stopwatch.GetElapsedTime(inicio).TotalMilliseconds;
    }

    private static Paquete[] Barajar(Paquete[] origen, int semilla)
    {
        var copia = (Paquete[])origen.Clone();
        var azar = new Random(semilla);
        for (int i = copia.Length - 1; i > 0; i--) // Fisher-Yates
        {
            int j = azar.Next(i + 1);
            (copia[i], copia[j]) = (copia[j], copia[i]);
        }

        return copia;
    }

    private static string[] Consultas(Paquete[] paquetes, int n, int semilla, int existentes, int inexistentes)
    {
        var azar = new Random(semilla ^ 0x5EED);
        var consultas = new string[existentes + inexistentes];
        for (int i = 0; i < existentes; i++)
        {
            consultas[i] = paquetes[azar.Next(n)].NumeroGuia;
        }

        for (int i = 0; i < inexistentes; i++)
        {
            consultas[existentes + i] = $"GUIA-{n + 1 + azar.Next(10 * n):D6}"; // fuera del rango emitido
        }

        return Barajar(consultas, semilla);
    }

    private static string[] Barajar(string[] origen, int semilla)
    {
        var azar = new Random(semilla);
        for (int i = origen.Length - 1; i > 0; i--)
        {
            int j = azar.Next(i + 1);
            (origen[i], origen[j]) = (origen[j], origen[i]);
        }

        return origen;
    }
}
