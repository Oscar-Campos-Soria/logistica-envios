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
        var datos = new DatosTamano(
            n,
            consecutivos,
            Barajar(consecutivos, semilla),
            Consultas(consecutivos, semilla, ConsultasExistentes, ConsultasInexistentes),
            Consultas(consecutivos, semilla, ConsultasExistentes / 10, ConsultasInexistentes / 10),
            Math.Log2(n));

        MedirTablaHash(datos);
        foreach ((string orden, Paquete[] paquetes) in new[] { ("consecutivas", datos.Consecutivos), ("aleatorias", datos.Aleatorios) })
        {
            MedirArboles(datos, orden, paquetes);
        }

        MedirBusquedasEnArreglo(datos);
    }

    /// <summary>Tabla hash con la dispersion de produccion (FNV-1a) y el contador como igualdad.</summary>
    private void MedirTablaHash(DatosTamano datos)
    {
        var igualdad = new ComparadorContador<string>(StringComparer.Ordinal, StringComparer.Ordinal);
        TablaHash<string, Paquete>? tabla = null;
        double construccion = Construir(() =>
        {
            tabla = new TablaHash<string, Paquete>(funcionDispersion: new DispersionFnv1a(), comparadorIgualdad: igualdad);
            foreach (Paquete p in datos.Consecutivos)
            {
                tabla.Agregar(p.NumeroGuia, p);
            }
        });
        Medir(
            new CasoBusqueda("TablaHash", "n/a", datos.N, datos.Consultas, igualdad, 1),
            new FormaEstructura(construccion, null, tabla!.FactorCarga, tabla.LongitudMaximaCadena),
            g => tabla.Contiene(g));
    }

    /// <summary>AVL y ABB construidos con las claves en el orden dado (el ABB con claves consecutivas degenera en lista).</summary>
    private void MedirArboles(DatosTamano datos, string orden, Paquete[] paquetes)
    {
        int n = datos.N;
        var cmpAvl = new ComparadorContador<string>(StringComparer.Ordinal);
        ArbolAvl<string, Paquete>? avl = null;
        double construccion = Construir(() =>
        {
            avl = new ArbolAvl<string, Paquete>(cmpAvl);
            foreach (Paquete p in paquetes)
            {
                avl.Agregar(p.NumeroGuia, p);
            }
        });
        Medir(new CasoBusqueda("ArbolAvl", orden, n, datos.Consultas, cmpAvl, datos.Log), new FormaEstructura(construccion, avl!.Altura, null, null), g => avl.Contiene(g));

        bool degenerado = orden == "consecutivas";
        if (degenerado && n > _contexto.Opciones.LimiteCuadratico)
        {
            _tabla.Agregar("busqueda", "ArbolBinarioBusqueda", orden, n, 0, null, null, null, null, null, null, n / 2.0, null, null, null, null, n, null, null, "omitido: O(n^2) al construir");
            _contexto.InformarOmitido("busq", $"ArbolBinarioBusqueda {orden} n={n}", "construir con claves ordenadas es O(n^2)");
            return;
        }

        var cmpAbb = new ComparadorContador<string>(StringComparer.Ordinal);
        ArbolBinarioBusqueda<string, Paquete>? abb = null;
        construccion = Construir(() =>
        {
            abb = new ArbolBinarioBusqueda<string, Paquete>(cmpAbb);
            foreach (Paquete p in paquetes)
            {
                abb.Agregar(p.NumeroGuia, p);
            }
        });
        Medir(
            new CasoBusqueda("ArbolBinarioBusqueda", orden, n, degenerado ? datos.ConsultasCortas : datos.Consultas, cmpAbb, degenerado ? n / 2.0 : datos.Log),
            new FormaEstructura(construccion, abb!.Altura, null, null),
            g => abb.Contiene(g));
    }

    /// <summary>Busqueda binaria sobre el arreglo de guias ordenado (el orden se hace fuera de lo medido) y secuencial.</summary>
    private void MedirBusquedasEnArreglo(DatosTamano datos)
    {
        int n = datos.N;
        string[] guias = new string[n];
        for (int i = 0; i < n; i++)
        {
            guias[i] = datos.Consecutivos[i].NumeroGuia;
        }

        var cmpBinaria = new ComparadorContador<string>(StringComparer.Ordinal);
        string[] ordenadas = (string[])guias.Clone();
        double construccion = Construir(() => QuickSort.Ordenar(ordenadas, n, StringComparer.Ordinal));
        Medir(
            new CasoBusqueda("BusquedaBinaria", "n/a", n, datos.Consultas, cmpBinaria, datos.Log),
            new FormaEstructura(construccion, null, null, null),
            g => BusquedaBinaria.Buscar(ordenadas, n, g, cmpBinaria) >= 0);

        var cmpSecuencial = new ComparadorContador<string>(StringComparer.Ordinal, StringComparer.Ordinal);
        Medir(
            new CasoBusqueda("BusquedaSecuencial", "n/a", n, datos.ConsultasCortas, cmpSecuencial, n / 2.0),
            new FormaEstructura(0, null, null, null),
            g => BusquedaSecuencial.Buscar(guias, n, g, cmpSecuencial) >= 0);
    }

    private void Medir(CasoBusqueda caso, FormaEstructura forma, Func<string, bool> buscar)
    {
        string[] consultas = caso.Consultas;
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
                caso.Contador.IniciarConteo();
                Tanda();
                caso.Contador.Activo = false;
            });
        double porBusqueda = (double)caso.Contador.Comparaciones / consultas.Length;
        double nsPorBusqueda = m.MedianaMs * 1e6 / consultas.Length;
        _tabla.Agregar(
            "busqueda", caso.Estructura, caso.Orden, caso.N, m.Repeticiones, m.MedianaMs, m.MinimoMs, m.MaximoMs, m.DesviacionMs, m.CpuMedianaMs,
            porBusqueda, caso.TeoricoPorBusqueda, porBusqueda / caso.TeoricoPorBusqueda,
            consultas.Length, nsPorBusqueda, forma.ConstruccionMs, forma.Altura, forma.FactorCarga, forma.CadenaMaxima, "medido");
        _contexto.Informar("busq", $"{caso.Estructura} {caso.Orden} n={caso.N} ({nsPorBusqueda:0} ns/busq.)", m);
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

    private static string[] Consultas(Paquete[] paquetes, int semilla, int existentes, int inexistentes)
    {
        int n = paquetes.Length;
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

    /// <summary>Datos compartidos por todas las estructuras de un mismo tamano n.</summary>
    private readonly record struct DatosTamano(
        int N, Paquete[] Consecutivos, Paquete[] Aleatorios, string[] Consultas, string[] ConsultasCortas, double Log);

    /// <summary>Que se mide: estructura, orden de construccion, consultas, contador y comparaciones teoricas por busqueda.</summary>
    private readonly record struct CasoBusqueda(
        string Estructura, string Orden, int N, string[] Consultas, ComparadorContador<string> Contador, double TeoricoPorBusqueda);

    /// <summary>Forma de la estructura construida (columnas opcionales del CSV segun la estructura).</summary>
    private readonly record struct FormaEstructura(double ConstruccionMs, int? Altura, double? FactorCarga, int? CadenaMaxima);
}
