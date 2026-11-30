using System.Globalization;
using System.Text;
using System.Text.Json;
using Logistica.Dominio.Entidades;
using Logistica.Dominio.Enumeraciones;
using Logistica.Estructuras.Excepciones;
using Logistica.Estructuras.Lineales;
using Logistica.Estructuras.NoLineales;
using Logistica.Servicios.Auditoria;
using Logistica.Servicios.Comun;

namespace Logistica.Consola.Diagramas;

/// <summary>
/// Pruebas de escritorio del reporte (seccion 10): ejecuta el codigo REAL sobre tres casos fijos y escribe en JSON lo que
/// el programa obtiene paso a paso, para compararlo contra lo calculado a mano (scripts/reporte/pruebas_escritorio.py).
/// <list type="number">
/// <item>Cola de prioridad: 6 pedidos Express y Estandar con fechas distintas y 3 desencolar, con la traza del monticulo.</item>
/// <item>Pila de auditoria: 4 operaciones, 2 deshacer, 1 rehacer y 1 operacion nueva (que vacia rehacer).</item>
/// <item>Cola circular de capacidad 5: llenar, sacar 2, meter 2 (vuelta del indice) y meter una mas (desbordamiento).</item>
/// </list>
/// </summary>
public static class PruebasEscritorio
{
    /// <summary>Nombre del archivo que escribe <c>--exportar-diagramas</c>.</summary>
    public const string Archivo = "pruebas_escritorio.json";

    private static readonly DateTime Inicio = new(2026, 11, 30, 8, 0, 0, DateTimeKind.Unspecified);

    private static readonly Prioridad[] Prioridades =
    {
        Prioridad.Estandar, Prioridad.Express, Prioridad.Estandar, Prioridad.Express, Prioridad.Estandar, Prioridad.Express,
    };

    /// <summary>Ejecuta los tres casos y devuelve lo obtenido en JSON (deterministico: no depende del reloj).</summary>
    /// <returns>Texto JSON con las propiedades <c>monticulo</c>, <c>pila</c> y <c>cola</c>.</returns>
    public static string Json()
    {
        using var flujo = new MemoryStream();
        using (var json = new Utf8JsonWriter(flujo, new JsonWriterOptions { Indented = true }))
        {
            json.WriteStartObject();
            Monticulo(json);
            Pila(json);
            Cola(json);
            json.WriteEndObject();
        }

        return Encoding.UTF8.GetString(flujo.ToArray());
    }

    private static void Monticulo(Utf8JsonWriter json)
    {
        var cola = new ColaPrioridad<long, ClavePrioridadDespacho>();
        var resultados = new long[3];
        TrazaOperacionMonticulo<long, ClavePrioridadDespacho>[] trazas;
        using (GrabacionMonticulo<long, ClavePrioridadDespacho> grabacion = TrazaColaPrioridad.Grabar(cola))
        {
            for (int folio = 1; folio <= Prioridades.Length; folio++)
            {
                cola.Encolar(folio, new ClavePrioridadDespacho(Prioridades[folio - 1], Inicio.AddMinutes(5 * (folio - 1)), folio));
            }

            for (int k = 0; k < resultados.Length; k++)
            {
                resultados[k] = cola.Desencolar();
            }

            trazas = grabacion.Operaciones();
        }

        json.WriteStartObject("monticulo");
        PedidosDelMonticulo(json);
        json.WriteStartArray("operaciones");
        for (int t = 0; t < trazas.Length; t++)
        {
            bool desencolar = trazas[t].Operacion == OperacionMonticulo.Desencolar;
            OperacionDelMonticulo(json, trazas[t], desencolar ? resultados[t - Prioridades.Length] : null);
        }

        json.WriteEndArray();
        json.WriteEndObject();
    }

    private static void PedidosDelMonticulo(Utf8JsonWriter json)
    {
        json.WriteStartArray("pedidos");
        for (int folio = 1; folio <= Prioridades.Length; folio++)
        {
            json.WriteStartObject();
            json.WriteNumber("folio", folio);
            json.WriteString("prioridad", Prioridades[folio - 1].ToString());
            json.WriteString("hora", Inicio.AddMinutes(5 * (folio - 1)).ToString("HH:mm", CultureInfo.InvariantCulture));
            json.WriteEndObject();
        }

        json.WriteEndArray();
    }

    private static void OperacionDelMonticulo(Utf8JsonWriter json, TrazaOperacionMonticulo<long, ClavePrioridadDespacho> traza, long? resultado)
    {
        EntradaMonticulo<long, ClavePrioridadDespacho>[][] estados = traza.Reproducir();
        json.WriteStartObject();
        json.WriteString("operacion", traza.Operacion.ToString());
        json.WriteNumber("folio", resultado ?? traza.Antes[^1].Elemento);
        json.WriteStartArray("pasos");
        for (int k = 0; k < traza.Pasos.Length; k++)
        {
            json.WriteStartObject();
            json.WriteString("tipo", traza.Pasos[k].Tipo.ToString());
            json.WriteNumber("i", traza.Pasos[k].I);
            json.WriteNumber("j", traza.Pasos[k].J);
            Folios(json, "arreglo", estados[k + 1]);
            json.WriteEndObject();
        }

        json.WriteEndArray();
        Folios(json, "final", estados[^1]);
        if (resultado is long folio)
        {
            json.WriteNumber("resultado", folio);
        }

        json.WriteEndObject();
    }

    private static void Folios(Utf8JsonWriter json, string nombre, EntradaMonticulo<long, ClavePrioridadDespacho>[] estado)
    {
        json.WriteStartArray(nombre);
        foreach (EntradaMonticulo<long, ClavePrioridadDespacho> entrada in estado)
        {
            json.WriteNumberValue(entrada.Elemento);
        }

        json.WriteEndArray();
    }

    private static void Pila(Utf8JsonWriter json)
    {
        var auditoria = new ServicioAuditoria(RelojSistema.Instancia);
        json.WriteStartArray("pila");
        int paso = 0;
        foreach (string nombre in new[] { "A", "B", "C", "D" })
        {
            auditoria.Ejecutar(new OperacionDeEscritorio(nombre));
            EstadoPila(json, auditoria, (++paso, $"Ejecutar {nombre}", string.Empty));
        }

        EstadoPila(json, auditoria, (++paso, "Deshacer", auditoria.Deshacer().Descripcion));
        EstadoPila(json, auditoria, (++paso, "Deshacer", auditoria.Deshacer().Descripcion));
        EstadoPila(json, auditoria, (++paso, "Rehacer", auditoria.Rehacer().Descripcion));
        auditoria.Ejecutar(new OperacionDeEscritorio("E"));
        EstadoPila(json, auditoria, (++paso, "Ejecutar E (nueva)", string.Empty));
        json.WriteEndArray();
    }

    private static void EstadoPila(Utf8JsonWriter json, ServicioAuditoria auditoria, (int Paso, string Operacion, string Resultado) fila)
    {
        string[] deshacer = auditoria.OperacionesParaDeshacer();
        json.WriteStartObject();
        json.WriteNumber("paso", fila.Paso);
        json.WriteString("operacion", fila.Operacion);
        json.WriteString("resultado", fila.Resultado);
        json.WriteString("cima", deshacer.Length > 0 ? deshacer[0] : string.Empty);
        Textos(json, "deshacer", deshacer);
        Textos(json, "rehacer", auditoria.OperacionesParaRehacer());
        json.WriteEndObject();
    }

    private static void Cola(Utf8JsonWriter json)
    {
        var cola = new ColaCircular<string>(5);
        json.WriteStartArray("cola");
        int paso = 0;
        for (int k = 1; k <= 5; k++)
        {
            cola.Encolar($"P{k}");
            EstadoCola(json, cola, (++paso, $"Encolar P{k}", "ok"));
        }

        EstadoCola(json, cola, (++paso, "Desencolar", cola.Desencolar()));
        EstadoCola(json, cola, (++paso, "Desencolar", cola.Desencolar()));
        cola.Encolar("P6");
        EstadoCola(json, cola, (++paso, "Encolar P6", "ok"));
        cola.Encolar("P7");
        EstadoCola(json, cola, (++paso, "Encolar P7", "ok"));
        string resultado = "ok";
        try
        {
            cola.Encolar("P8");
        }
        catch (DesbordamientoException ex)
        {
            resultado = ex.GetType().Name;
        }

        EstadoCola(json, cola, (++paso, "Encolar P8", resultado));
        json.WriteEndArray();
    }

    private static void EstadoCola(Utf8JsonWriter json, ColaCircular<string> cola, (int Paso, string Operacion, string Resultado) fila)
    {
        json.WriteStartObject();
        json.WriteNumber("paso", fila.Paso);
        json.WriteString("operacion", fila.Operacion);
        json.WriteString("resultado", fila.Resultado);
        json.WriteStartArray("arreglo");
        foreach (string? casilla in cola.Casillas())
        {
            json.WriteStringValue(casilla);
        }

        json.WriteEndArray();
        json.WriteNumber("frente", cola.IndiceFrente);
        json.WriteNumber("final", cola.IndiceFinal);
        json.WriteNumber("contar", cola.Contar);
        json.WriteEndObject();
    }

    private static void Textos(Utf8JsonWriter json, string nombre, string[] textos)
    {
        json.WriteStartArray(nombre);
        foreach (string texto in textos)
        {
            json.WriteStringValue(texto);
        }

        json.WriteEndArray();
    }

    /// <summary>Operacion minima para la prueba de escritorio de las pilas: solo lleva su nombre como descripcion.</summary>
    private sealed class OperacionDeEscritorio : IOperacionRevertible
    {
        public OperacionDeEscritorio(string nombre)
        {
            Descripcion = nombre;
        }

        public string Descripcion { get; }

        public void Ejecutar()
        {
        }

        public void Revertir()
        {
        }
    }
}
