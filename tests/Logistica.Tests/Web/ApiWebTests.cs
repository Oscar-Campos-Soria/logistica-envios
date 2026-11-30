using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Logistica.Web.Dtos;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Logistica.Tests.Web;

/// <summary>
/// Pruebas de integracion de la API con un servidor en memoria. Cada prueba crea su propia aplicacion (la sesion es un
/// singleton mutable): asi no dependen del orden. Datos precargados: 30 pedidos procesados, 3 despachados y 1 deshecho.
/// </summary>
public sealed class ApiWebTests
{
    private static async Task<T> Leer<T>(HttpResponseMessage respuesta)
    {
        Assert.True(respuesta.IsSuccessStatusCode, $"{(int)respuesta.StatusCode}: {await respuesta.Content.ReadAsStringAsync()}");
        return (await respuesta.Content.ReadFromJsonAsync<T>())!;
    }

    private static async Task<JsonElement> Problema(HttpResponseMessage respuesta, HttpStatusCode esperado)
    {
        Assert.Equal(esperado, respuesta.StatusCode);
        Assert.Equal("application/problem+json", respuesta.Content.Headers.ContentType?.MediaType);
        return await respuesta.Content.ReadFromJsonAsync<JsonElement>();
    }

    [Fact]
    public async Task Dashboard_DatosPrecargados_ConteosDeLaSesion()
    {
        using var fabrica = new WebApplicationFactory<Program>();
        using HttpClient cliente = fabrica.CreateClient();

        DashboardDto d = await Leer<DashboardDto>(await cliente.GetAsync("/api/dashboard"));

        Assert.Equal(28, Array.Find(d.PedidosPorEstado, e => e.Estado == "EnColaDespacho")!.Cantidad);
        Assert.Equal(2, Array.Find(d.PedidosPorEstado, e => e.Estado == "Despachado")!.Cantidad);
        Assert.Equal(7, d.PedidosPorEstado.Length);
        Assert.Equal((0, 28, 2, 0), (d.EnBuffer, d.EnCola, d.PendientesDeCarga, d.Entregados));
        Assert.Equal(3, d.Flota.Length);
        Assert.Equal((2, 1), (d.OperacionesDeshacer, d.OperacionesRehacer));
        Assert.Equal(new SesionDto(20261129, "estatico"), d.Sesion);
    }

    [Fact]
    public async Task Despacho_GetGenerarYProcesar_BufferCircularYTrazasDeEncolar()
    {
        using var fabrica = new WebApplicationFactory<Program>();
        using HttpClient cliente = fabrica.CreateClient();

        DespachoDto inicial = await Leer<DespachoDto>(await cliente.GetAsync("/api/despacho"));
        Assert.Equal(("estatico", 50, 30, 30), (inicial.Buffer.Tipo, inicial.Buffer.Capacidad, inicial.Buffer.IndiceFrente, inicial.Buffer.IndiceFinal));
        Assert.Empty(inicial.Buffer.Elementos);
        Assert.Equal(28, inicial.Monticulo.Length);
        Assert.Equal(30, inicial.Pedidos.Length);

        ResultadoGenerarDto generado = await Leer<ResultadoGenerarDto>(await cliente.PostAsJsonAsync("/api/despacho/generar", new SolicitudGenerar(5)));
        Assert.Equal(5, generado.Generados);
        Assert.Equal((5, 35), (generado.Estado.Buffer.Elementos.Length, generado.Estado.Buffer.IndiceFinal));

        ResultadoProcesarDto procesado = await Leer<ResultadoProcesarDto>(await cliente.PostAsync("/api/despacho/procesar", null));
        Assert.Equal(5, procesado.Procesados);
        Assert.Equal(5, procesado.Trazas.Length);
        Assert.All(procesado.Trazas, t =>
        {
            Assert.Equal("Encolar", t.Operacion);
            Assert.Equal(t.Pasos.Length + 1, t.Estados.Length);
        });
        Assert.Equal(33, procesado.Estado.Monticulo.Length);
        Assert.Equal(procesado.Estado.Monticulo, procesado.Trazas[^1].Estados[^1]);
    }

    [Fact]
    public async Task Despachar_SacaLaRaizConSuTrazaYQuedaEnLaAuditoria()
    {
        using var fabrica = new WebApplicationFactory<Program>();
        using HttpClient cliente = fabrica.CreateClient();
        DespachoDto antes = await Leer<DespachoDto>(await cliente.GetAsync("/api/despacho"));

        ResultadoDespacharDto r = await Leer<ResultadoDespacharDto>(await cliente.PostAsync("/api/despacho/despachar", null));

        Assert.Equal(antes.Monticulo[0].Folio, r.Despachado.Folio);
        Assert.Equal("Despachado", r.Despachado.Estado);
        Assert.Equal("Desencolar", r.Trazas[0].Operacion);
        Assert.Equal(new PasoMonticuloDto("Desencolar", 0, 27, "Intercambiar"), r.Trazas[0].Pasos[0]);
        Assert.Equal(27, r.Estado.Monticulo.Length);
        Assert.Equal(3, r.Estado.PendientesDeCarga.Length);
        AuditoriaDto auditoria = await Leer<AuditoriaDto>(await cliente.GetAsync("/api/auditoria"));
        Assert.StartsWith("Despachar pedido", auditoria.Deshacer[0]);
        Assert.Empty(auditoria.Rehacer); // una operacion nueva vacia la pila de rehacer
    }

    [Fact]
    public async Task CancelarYDeshacer_ElPedidoVuelveALaCola()
    {
        using var fabrica = new WebApplicationFactory<Program>();
        using HttpClient cliente = fabrica.CreateClient();
        long folio = (await Leer<DespachoDto>(await cliente.GetAsync("/api/despacho"))).Monticulo[5].Folio;

        ResultadoCancelarDto cancelado = await Leer<ResultadoCancelarDto>(await cliente.PostAsync($"/api/despacho/cancelar/{folio}", null));
        Assert.Equal("Cancelado", cancelado.Cancelado.Estado);

        ResultadoAuditoriaDto deshecho = await Leer<ResultadoAuditoriaDto>(await cliente.PostAsync("/api/auditoria/deshacer", null));
        Assert.Equal(("deshacer", $"Cancelar pedido {folio}"), (deshecho.Accion, deshecho.Descripcion));
        Assert.Equal($"Cancelar pedido {folio}", deshecho.Estado.Rehacer[0]);
        DespachoDto despues = await Leer<DespachoDto>(await cliente.GetAsync("/api/despacho"));
        Assert.Equal("EnColaDespacho", Array.Find(despues.Pedidos, p => p.Folio == folio)!.Estado);

        ResultadoAuditoriaDto rehecho = await Leer<ResultadoAuditoriaDto>(await cliente.PostAsync("/api/auditoria/rehacer", null));
        Assert.Equal("rehacer", rehecho.Accion);
        Assert.Contains("Rehacer", Array.ConvertAll(rehecho.Estado.Bitacora, b => b.Tipo));
    }

    [Fact]
    public async Task ProblemDetails_ColaVaciaFolioInexistenteYCantidadInvalida()
    {
        using var fabrica = new WebApplicationFactory<Program>();
        using HttpClient cliente = fabrica.CreateClient();

        JsonElement inexistente = await Problema(await cliente.PostAsync("/api/despacho/cancelar/999", null), HttpStatusCode.NotFound);
        Assert.Equal("ClaveNoEncontradaException", inexistente.GetProperty("tipo").GetString());
        Assert.Equal("ServicioDespacho", inexistente.GetProperty("estructura").GetString());

        JsonElement cantidad = await Problema(await cliente.PostAsJsonAsync("/api/despacho/generar", new SolicitudGenerar(0)), HttpStatusCode.BadRequest);
        Assert.Equal("La cantidad de pedidos debe estar entre 1 y 100 (recibida: 0).", cantidad.GetProperty("detail").GetString());

        for (int i = 0; i < 28; i++)
        {
            Assert.Equal(HttpStatusCode.OK, (await cliente.PostAsync("/api/despacho/despachar", null)).StatusCode);
        }

        JsonElement vacia = await Problema(await cliente.PostAsync("/api/despacho/despachar", null), HttpStatusCode.Conflict);
        Assert.Equal("EstructuraVaciaException", vacia.GetProperty("tipo").GetString());
        Assert.Equal("No hay pedidos en la cola de despacho.", vacia.GetProperty("detail").GetString());

        await Problema(await cliente.PostAsync("/api/auditoria/rehacer", null), HttpStatusCode.Conflict); // rehacer vacia tras despachar
    }

    [Fact]
    public async Task Reiniciar_MismaSemilla_MismosDatos()
    {
        using var fabrica = new WebApplicationFactory<Program>();
        using HttpClient cliente = fabrica.CreateClient();

        static string Huella(DespachoDto d) => string.Join(";", Array.ConvertAll(d.Pedidos, p => $"{p.Folio}:{p.Prioridad}:{p.PesoKg}:{p.Estado}"))
            + "|" + string.Join(",", Array.ConvertAll(d.Monticulo, e => e.Folio));

        await Leer<SesionDto>(await cliente.PostAsJsonAsync("/api/sesion/reiniciar", new SolicitudReinicio(7, null)));
        string primera = Huella(await Leer<DespachoDto>(await cliente.GetAsync("/api/despacho")));
        await cliente.PostAsync("/api/despacho/despachar", null); // ensuciar el estado
        SesionDto sesion = await Leer<SesionDto>(await cliente.PostAsJsonAsync("/api/sesion/reiniciar", new SolicitudReinicio(7, null)));
        string segunda = Huella(await Leer<DespachoDto>(await cliente.GetAsync("/api/despacho")));
        await Leer<SesionDto>(await cliente.PostAsJsonAsync("/api/sesion/reiniciar", new SolicitudReinicio(8, null)));
        string otra = Huella(await Leer<DespachoDto>(await cliente.GetAsync("/api/despacho")));

        Assert.Equal(new SesionDto(7, "estatico"), sesion);
        Assert.Equal(primera, segunda);
        Assert.NotEqual(primera, otra);
    }

    [Fact]
    public async Task Reiniciar_BufferDinamicoSinCuerpoYTipoInvalido()
    {
        using var fabrica = new WebApplicationFactory<Program>();
        using HttpClient cliente = fabrica.CreateClient();

        await Leer<SesionDto>(await cliente.PostAsJsonAsync("/api/sesion/reiniciar", new SolicitudReinicio(null, "dinamico")));
        BufferDto buffer = (await Leer<DespachoDto>(await cliente.GetAsync("/api/despacho"))).Buffer;
        Assert.Equal(("dinamico", (int?)null, (int?)null), (buffer.Tipo, buffer.Capacidad, buffer.IndiceFrente));

        Assert.Equal(new SesionDto(20261129, "estatico"), await Leer<SesionDto>(await cliente.PostAsync("/api/sesion/reiniciar", null)));
        await Problema(await cliente.PostAsJsonAsync("/api/sesion/reiniciar", new SolicitudReinicio(1, "xyz")), HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Despachar_VeintePeticionesConcurrentes_NoCorrompenElEstado()
    {
        using var fabrica = new WebApplicationFactory<Program>();
        using HttpClient cliente = fabrica.CreateClient();

        var tareas = new Task<HttpResponseMessage>[20];
        for (int i = 0; i < tareas.Length; i++)
        {
            tareas[i] = cliente.PostAsync("/api/despacho/despachar", null);
        }

        HttpResponseMessage[] respuestas = await Task.WhenAll(tareas);
        var folios = new HashSet<long>();
        foreach (HttpResponseMessage r in respuestas)
        {
            folios.Add((await Leer<ResultadoDespacharDto>(r)).Despachado.Folio);
        }

        DashboardDto d = await Leer<DashboardDto>(await cliente.GetAsync("/api/dashboard"));
        Assert.Equal(20, folios.Count); // ningun pedido se despacho dos veces
        Assert.Equal(22, d.PendientesDeCarga); // 2 precargados + 20
        Assert.Equal(8, d.EnCola);
        Assert.Equal(22, Array.Find(d.PedidosPorEstado, e => e.Estado == "Despachado")!.Cantidad);
        Assert.Equal(22, d.OperacionesDeshacer);
    }
}
