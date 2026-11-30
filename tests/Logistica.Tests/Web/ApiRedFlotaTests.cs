using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Logistica.Servicios.Ruteo;
using Logistica.Web.Dtos;
using Logistica.Web.Red;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Logistica.Tests.Web;

/// <summary>Pruebas de integracion de W2: red, rutas con traza de Dijkstra, flota y reparto (cada prueba con su servidor).</summary>
public sealed class ApiRedFlotaTests
{
    private static async Task<T> Leer<T>(HttpResponseMessage respuesta)
    {
        Assert.True(respuesta.IsSuccessStatusCode, $"{(int)respuesta.StatusCode}: {await respuesta.Content.ReadAsStringAsync()}");
        return (await respuesta.Content.ReadFromJsonAsync<T>())!;
    }

    private static async Task<JsonElement> Problema(HttpResponseMessage respuesta, HttpStatusCode esperado, string tipo)
    {
        Assert.Equal(esperado, respuesta.StatusCode);
        JsonElement problema = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(tipo, problema.GetProperty("tipo").GetString());
        return problema;
    }

    private static Task<HttpResponseMessage> Ruta(HttpClient cliente, string origen, string destino) =>
        cliente.PostAsJsonAsync("/api/rutas/calcular", new SolicitudRuta(origen, destino));

    [Fact]
    public async Task Red_Completa_NodosConCoordenadasAristasYMatriz()
    {
        using var fabrica = new WebApplicationFactory<Program>();
        using HttpClient cliente = fabrica.CreateClient();

        RedDto red = await Leer<RedDto>(await cliente.GetAsync("/api/red"));

        Assert.Equal(18, red.Nodos.Length);
        Assert.All(red.Nodos, n => Assert.Equal(DisposicionRed.Posicion(n.Codigo), new PosicionNodo(n.Codigo, n.X, n.Y)));
        Assert.Equal(25, red.Aristas.Length); // una por calle de RedEjemplo
        Assert.Equal(20, red.Aristas.Count(a => a.DobleSentido));
        Assert.Contains(new AristaRedDto("ACO-01", "ACO-04", 18, false), red.Aristas);
        Assert.Contains(new AristaRedDto("DOM-12", "DOM-11", 2, false), red.Aristas);
        Assert.DoesNotContain(red.Aristas, a => a.Destino == "DOM-12");
        Assert.Equal(("DOM-12", 1000.0, 700.0), (red.Inaccesible, red.Ancho, red.Alto));
        Assert.Equal(RedEjemplo.CodigosNoDomicilio, red.Matriz.Codigos);
        Assert.Equal(new double?[] { 0, 25, 8.5, 12, null, null }, red.Matriz.Km[0]);
        Assert.Equal(18, red.Matriz.Km[2][5]); // ACO-01 -> ACO-04 (un solo sentido)
        Assert.Null(red.Matriz.Km[5][2]);
    }

    [Fact]
    public async Task Calcular_Alm01ADom07_24KmMismaRutaQueLaConsolaYTrazaCompleta()
    {
        using var fabrica = new WebApplicationFactory<Program>();
        using HttpClient cliente = fabrica.CreateClient();
        RutaEntrega consola = new ServicioRuteo(RedEjemplo.Crear()).CalcularRuta("ALM-01", "DOM-07");

        ResultadoRutaDto r = await Leer<ResultadoRutaDto>(await Ruta(cliente, "ALM-01", "DOM-07"));

        Assert.Equal(24, r.DistanciaKm, 9);
        Assert.Equal(Array.ConvertAll(consola.Camino, n => n.Codigo), r.Camino);
        Assert.Equal(new[] { "ALM-01", "ACO-02", "ACO-03", "DOM-05", "DOM-07" }, r.Camino);
        Assert.Equal(24, r.HojaDeRuta[^1].AcumuladoKm, 9);
        Assert.Equal(r.Pasos.Length + 1, r.Estados.Length);
        Assert.Equal(17, r.Pasos.Length); // todos los nodos menos DOM-12 (inalcanzable)
        Assert.Equal("ALM-01", r.Pasos[0].Extraido);
        int dom07 = Array.IndexOf(r.Vertices, "DOM-07");
        Assert.Null(r.Estados[0].Distancias[dom07]);
        Assert.Equal(24, r.Estados[^1].Distancias[dom07]!.Value, 9);
        Assert.Equal("DOM-05", r.Estados[^1].Predecesores[dom07]);
        Assert.Null(r.Estados[^1].Distancias[Array.IndexOf(r.Vertices, "DOM-12")]);
        Assert.Equal(new[] { new EntradaColaDto("ALM-01", 0, false) }, r.Estados[0].Cola);
    }

    [Fact]
    public async Task Calcular_ErroresComoProblemDetails()
    {
        using var fabrica = new WebApplicationFactory<Program>();
        using HttpClient cliente = fabrica.CreateClient();

        JsonElement inaccesible = await Problema(await Ruta(cliente, "ALM-01", "DOM-12"), HttpStatusCode.Conflict, "CaminoInexistenteException");
        Assert.Equal("ServicioRuteo", inaccesible.GetProperty("estructura").GetString());
        Assert.Contains("DOM-12", inaccesible.GetProperty("detail").GetString());

        await Problema(await Ruta(cliente, "ALM-01", "XXX-99"), HttpStatusCode.NotFound, "ClaveNoEncontradaException");
        await Problema(await Ruta(cliente, "XXX-99", "ALM-01"), HttpStatusCode.NotFound, "ClaveNoEncontradaException");
        await Problema(await Ruta(cliente, null!, "ALM-01"), HttpStatusCode.BadRequest, "ArgumentNullException");
    }

    [Fact]
    public async Task Flujo_AsignarIniciarEntregarFallidaYDeshacer_EstadosConsistentes()
    {
        using var fabrica = new WebApplicationFactory<Program>();
        using HttpClient cliente = fabrica.CreateClient();

        ResultadoAsignarDto asignacion = await Leer<ResultadoAsignarDto>(await cliente.PostAsync("/api/flota/asignar", null));
        Assert.NotEmpty(asignacion.Asignaciones);
        Assert.Equal("PendientesDeCarga", asignacion.Asignaciones[0].Origen); // los 2 despachados precargados van primero
        string placa = asignacion.Asignaciones[0].Placa;

        RecorridoDto planificado = await Leer<RecorridoDto>(await cliente.GetAsync($"/api/flota/{placa}/recorrido"));
        Assert.False(planificado.EnRuta);
        Assert.NotEmpty(planificado.Paradas);

        FlotaDto enRuta = (await Leer<ResultadoFlotaDto>(await cliente.PostAsync($"/api/flota/{placa}/iniciar-ruta", null))).Estado;
        VehiculoFlotaDto vehiculo = Array.Find(enRuta.Vehiculos, v => v.Placa == placa)!;
        Assert.Equal("EnRuta", vehiculo.Estado);
        Assert.All(vehiculo.Pedidos, p => Assert.Equal("EnRuta", p.Estado));
        Assert.True(vehiculo.Pedidos.Length >= 2);
        (long entregado, long fallido) = (vehiculo.Pedidos[0].Folio, vehiculo.Pedidos[1].Folio);
        Assert.True((await Leer<RecorridoDto>(await cliente.GetAsync($"/api/flota/{placa}/recorrido"))).EnRuta);

        FlotaDto trasEntrega = (await Leer<ResultadoFlotaDto>(await cliente.PostAsync($"/api/reparto/entregar/{entregado}", null))).Estado;
        Assert.Equal(1, trasEntrega.Entregados);
        ResultadoFlotaDto trasFallida = await Leer<ResultadoFlotaDto>(
            await cliente.PostAsJsonAsync($"/api/reparto/fallida/{fallido}", new SolicitudEntregaFallida("Cliente ausente")));
        Assert.Equal(1, trasFallida.Estado.EntregasFallidas);
        Assert.Equal(1, trasFallida.Estado.PendientesDeCarga);
        Assert.EndsWith("Cliente ausente", trasFallida.Mensaje);
        Assert.Equal("Despachado", await EstadoPedido(cliente, fallido));

        ResultadoAuditoriaDto deshecho = await Leer<ResultadoAuditoriaDto>(await cliente.PostAsync("/api/auditoria/deshacer", null));
        Assert.StartsWith($"Entrega fallida del pedido {fallido}", deshecho.Descripcion);
        Assert.Equal("EnRuta", await EstadoPedido(cliente, fallido));
        Assert.Equal("Entregado", await EstadoPedido(cliente, entregado));
        DashboardDto d = await Leer<DashboardDto>(await cliente.GetAsync("/api/dashboard"));
        Assert.Equal((1, 0, 1, 0), (d.Entregados, d.EntregasFallidas, d.VehiculosEnRuta, d.PendientesDeCarga));
        FlotaDto flota = await Leer<FlotaDto>(await cliente.GetAsync("/api/flota"));
        Assert.Contains(Array.Find(flota.Vehiculos, v => v.Placa == placa)!.Pedidos, p => p.Folio == fallido);
    }

    [Fact]
    public async Task FinalizarRuta_ConPedidos400YSinPedidosVuelveABase()
    {
        using var fabrica = new WebApplicationFactory<Program>();
        using HttpClient cliente = fabrica.CreateClient();
        string placa = (await Leer<ResultadoAsignarDto>(await cliente.PostAsync("/api/flota/asignar", null))).Asignaciones[0].Placa;
        await Problema(await cliente.PostAsync($"/api/flota/{placa}/finalizar-ruta", null), HttpStatusCode.BadRequest, "ReglaDeNegocioException"); // aun en base
        FlotaDto flota = (await Leer<ResultadoFlotaDto>(await cliente.PostAsync($"/api/flota/{placa}/iniciar-ruta", null))).Estado;

        JsonElement conPedidos = await Problema(await cliente.PostAsync($"/api/flota/{placa}/finalizar-ruta", null), HttpStatusCode.BadRequest, "ReglaDeNegocioException");
        Assert.Contains("todavia lleva", conPedidos.GetProperty("detail").GetString());

        foreach (PedidoDto p in Array.Find(flota.Vehiculos, v => v.Placa == placa)!.Pedidos)
        {
            await Leer<ResultadoFlotaDto>(await cliente.PostAsync($"/api/reparto/entregar/{p.Folio}", null));
        }

        ResultadoFlotaDto final = await Leer<ResultadoFlotaDto>(await cliente.PostAsync($"/api/flota/{placa}/finalizar-ruta", null));
        Assert.Equal($"Finalizar ruta del vehiculo {placa}", final.Mensaje);
        Assert.Equal("EnBase", Array.Find(final.Estado.Vehiculos, v => v.Placa == placa)!.Estado);
    }

    [Fact]
    public async Task Flota_PlacaYFolioInexistentesYMotivoVacio()
    {
        using var fabrica = new WebApplicationFactory<Program>();
        using HttpClient cliente = fabrica.CreateClient();

        await Problema(await cliente.GetAsync("/api/flota/ZZZ-000/recorrido"), HttpStatusCode.NotFound, "ClaveNoEncontradaException");
        await Problema(await cliente.PostAsync("/api/flota/ZZZ-000/iniciar-ruta", null), HttpStatusCode.NotFound, "ClaveNoEncontradaException");
        await Problema(await cliente.PostAsync("/api/flota/ZZZ-000/finalizar-ruta", null), HttpStatusCode.NotFound, "ClaveNoEncontradaException");
        await Problema(await cliente.PostAsync("/api/reparto/entregar/999", null), HttpStatusCode.NotFound, "ClaveNoEncontradaException");
        await Problema(await cliente.PostAsJsonAsync("/api/reparto/fallida/999", new SolicitudEntregaFallida(" ")), HttpStatusCode.BadRequest, "ArgumentException");
        await Problema(await cliente.PostAsync("/api/flota/VAN-150/iniciar-ruta", null), HttpStatusCode.BadRequest, "ReglaDeNegocioException"); // sin carga

        FlotaDto flota = await Leer<FlotaDto>(await cliente.GetAsync("/api/flota"));
        Assert.Equal(new[] { "VAN-150", "CAM-200", "CAM-300" }, Array.ConvertAll(flota.Vehiculos, v => v.Placa));
        Assert.All(flota.Vehiculos, v => Assert.Equal(("EnBase", "ALM-01", 0), (v.Estado, v.Base, v.Pedidos.Length)));
        Assert.Equal((28, 2), (flota.EnCola, flota.PendientesDeCarga));
    }

    private static async Task<string> EstadoPedido(HttpClient cliente, long folio) =>
        Array.Find((await Leer<DespachoDto>(await cliente.GetAsync("/api/despacho"))).Pedidos, p => p.Folio == folio)!.Estado;
}
