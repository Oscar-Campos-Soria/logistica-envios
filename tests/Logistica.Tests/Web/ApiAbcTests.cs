using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Logistica.Web.Dtos;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Logistica.Tests.Web;

/// <summary>W3: altas, consultas, cambios y bajas de clientes, pedidos y vehiculos por la API.</summary>
public sealed class ApiAbcTests
{
    private static async Task<T> Leer<T>(HttpResponseMessage respuesta)
    {
        Assert.True(respuesta.IsSuccessStatusCode, $"{(int)respuesta.StatusCode}: {await respuesta.Content.ReadAsStringAsync()}");
        return (await respuesta.Content.ReadFromJsonAsync<T>())!;
    }

    private static async Task<JsonElement> Problema(HttpResponseMessage respuesta, HttpStatusCode esperado, string tipo)
    {
        Assert.True(esperado == respuesta.StatusCode, $"{(int)respuesta.StatusCode}: {await respuesta.Content.ReadAsStringAsync()}");
        JsonElement problema = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(tipo, problema.GetProperty("tipo").GetString());
        return problema;
    }

    private static Task<HttpResponseMessage> AltaPedido(HttpClient cliente, int clienteId, params (double Peso, string Prioridad)[] paquetes) =>
        cliente.PostAsJsonAsync("/api/pedidos", new SolicitudPedido(clienteId, Array.ConvertAll(paquetes, p => new SolicitudPaquete(p.Peso, p.Prioridad))));

    [Fact]
    public async Task Clientes_CrudCompleto()
    {
        using var fabrica = new WebApplicationFactory<Program>();
        using HttpClient http = fabrica.CreateClient();

        ClienteDto[] iniciales = await Leer<ClienteDto[]>(await http.GetAsync("/api/clientes"));
        ClienteDto nuevo = await Leer<ClienteDto>(await http.PostAsJsonAsync("/api/clientes", new SolicitudCliente("Papeleria Sol", "DOM-04")));
        ClienteDto leido = await Leer<ClienteDto>(await http.GetAsync($"/api/clientes/{nuevo.Id}"));
        ClienteDto cambiado = await Leer<ClienteDto>(await http.PutAsJsonAsync($"/api/clientes/{nuevo.Id}", new SolicitudCliente("Papeleria Luna", "DOM-12")));
        HttpResponseMessage borrado = await http.DeleteAsync($"/api/clientes/{nuevo.Id}");

        Assert.Equal(22, iniciales.Length);
        Assert.Equal((23, "Papeleria Sol", "DOM-04", true, 0), (nuevo.Id, nuevo.Nombre, nuevo.Domicilio, nuevo.Accesible, nuevo.PedidosActivos));
        Assert.Equal(nuevo, leido);
        Assert.Equal(("Papeleria Luna", "DOM-12", false), (cambiado.Nombre, cambiado.Domicilio, cambiado.Accesible));
        Assert.Equal(HttpStatusCode.NoContent, borrado.StatusCode);
        await Problema(await http.GetAsync($"/api/clientes/{nuevo.Id}"), HttpStatusCode.NotFound, "ClaveNoEncontradaException");
        Assert.Equal(22, (await Leer<ClienteDto[]>(await http.GetAsync("/api/clientes"))).Length);
    }

    [Fact]
    public async Task Clientes_ValidacionesIndicanElCampo_YConPedidoActivo409()
    {
        using var fabrica = new WebApplicationFactory<Program>();
        using HttpClient http = fabrica.CreateClient();

        JsonElement sinNombre = await Problema(await http.PostAsJsonAsync("/api/clientes", new SolicitudCliente("  ", "DOM-01")), HttpStatusCode.BadRequest, "ArgumentException");
        JsonElement noDomicilio = await Problema(await http.PostAsJsonAsync("/api/clientes", new SolicitudCliente("X", "ACO-01")), HttpStatusCode.BadRequest, "ArgumentException");
        await Problema(await http.PostAsJsonAsync("/api/clientes", new SolicitudCliente("X", "DOM-77")), HttpStatusCode.NotFound, "ClaveNoEncontradaException");
        await Problema(await http.PutAsJsonAsync("/api/clientes/999", new SolicitudCliente("X", "DOM-01")), HttpStatusCode.NotFound, "ClaveNoEncontradaException");
        JsonElement activo = await Problema(await http.DeleteAsync("/api/clientes/1"), HttpStatusCode.Conflict, "ReglaDeNegocioException");

        Assert.Equal("nombre", sinNombre.GetProperty("campo").GetString());
        Assert.Equal("domicilio", noDomicilio.GetProperty("campo").GetString());
        Assert.Contains("pedido(s) activo(s)", activo.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Pedidos_AltaManualApareceEnLaListaEnElDetalleYEnLaBusquedaDeGuia()
    {
        using var fabrica = new WebApplicationFactory<Program>();
        using HttpClient http = fabrica.CreateClient();

        ResultadoPedidoDto alta = await Leer<ResultadoPedidoDto>(await AltaPedido(http, 5, (2.5, "Express"), (10, "Estandar")));
        PedidoDto[] lista = await Leer<PedidoDto[]>(await http.GetAsync("/api/pedidos"));
        PedidoDetalleDto detalle = await Leer<PedidoDetalleDto>(await http.GetAsync($"/api/pedidos/{alta.Pedido.Folio}"));
        BusquedaGuiaDto guia = await Leer<BusquedaGuiaDto>(await http.GetAsync($"/api/guias/{alta.Guias[1]}"));

        Assert.Equal(("Express", "Registrado", 12.5, 2), (alta.Pedido.Prioridad, alta.Pedido.Estado, alta.Pedido.PesoKg, alta.Guias.Length));
        Assert.Contains(lista, p => p.Folio == alta.Pedido.Folio);
        Assert.Equal(alta.Guias, Array.ConvertAll(detalle.Paquetes, p => p.Guia));
        Assert.Equal((5, "DOM-05"), (detalle.ClienteId, detalle.Destino));
        Assert.True(guia.Encontrada);
        Assert.Equal((alta.Guias[1], 10.0, alta.Pedido.Folio), (guia.Paquete!.Guia, guia.Paquete.PesoKg, guia.Pedido!.Folio));
        Assert.True(guia.MicrosegundosHash >= 0 && guia.MicrosegundosSecuencial >= 0);
        Assert.False((await Leer<BusquedaGuiaDto>(await http.GetAsync("/api/guias/GUIA-999999"))).Encontrada);
    }

    [Fact]
    public async Task Pedidos_FiltrosPorEstadoPrioridadYTexto_YCancelarConHistorial()
    {
        using var fabrica = new WebApplicationFactory<Program>();
        using HttpClient http = fabrica.CreateClient();
        ResultadoPedidoDto alta = await Leer<ResultadoPedidoDto>(await AltaPedido(http, 7, (1, "Estandar")));

        PedidoDto[] registrados = await Leer<PedidoDto[]>(await http.GetAsync("/api/pedidos?estado=Registrado"));
        PedidoDto[] express = await Leer<PedidoDto[]>(await http.GetAsync("/api/pedidos?prioridad=Express"));
        PedidoDto[] porGuia = await Leer<PedidoDto[]>(await http.GetAsync($"/api/pedidos?texto={alta.Guias[0].ToLowerInvariant()}"));
        PedidoDto[] porCliente = await Leer<PedidoDto[]>(await http.GetAsync("/api/pedidos?texto=cliente%200007"));
        await Leer<ResultadoCancelarDto>(await http.PostAsync($"/api/pedidos/{alta.Pedido.Folio}/cancelar", null));
        PedidoDetalleDto detalle = await Leer<PedidoDetalleDto>(await http.GetAsync($"/api/pedidos/{alta.Pedido.Folio}"));

        Assert.Equal(new[] { alta.Pedido.Folio }, Array.ConvertAll(registrados, p => p.Folio));
        Assert.All(express, p => Assert.Equal("Express", p.Prioridad));
        Assert.Equal(alta.Pedido.Folio, Assert.Single(porGuia).Folio);
        Assert.All(porCliente, p => Assert.Equal("Cliente 0007", p.Cliente));
        Assert.Equal("Cancelado", detalle.Pedido.Estado);
        Assert.Equal($"Cancelar pedido {alta.Pedido.Folio}", Assert.Single(detalle.Historial).Descripcion);
        await Problema(await http.GetAsync("/api/pedidos?estado=Volando"), HttpStatusCode.BadRequest, "ArgumentException");
        await Problema(await http.GetAsync("/api/pedidos/999"), HttpStatusCode.NotFound, "ClaveNoEncontradaException");
    }

    [Fact]
    public async Task Pedidos_ValidacionesDelAlta()
    {
        using var fabrica = new WebApplicationFactory<Program>();
        using HttpClient http = fabrica.CreateClient();

        JsonElement peso = await Problema(await AltaPedido(http, 1, (0.05, "Express")), HttpStatusCode.BadRequest, "ArgumentOutOfRangeException");
        JsonElement prioridad = await Problema(await AltaPedido(http, 1, (1, "Urgente")), HttpStatusCode.BadRequest, "ArgumentException");
        JsonElement vacio = await Problema(await AltaPedido(http, 1), HttpStatusCode.BadRequest, "ArgumentException");
        await Problema(await AltaPedido(http, 999, (1, "Express")), HttpStatusCode.NotFound, "ClaveNoEncontradaException");

        Assert.Equal(("pesoKg", "prioridad", "paquetes"), (peso.GetProperty("campo").GetString(), prioridad.GetProperty("campo").GetString(), vacio.GetProperty("campo").GetString()));
        Assert.Equal(30, (await Leer<PedidoDto[]>(await http.GetAsync("/api/pedidos"))).Length);
    }

    [Fact]
    public async Task Vehiculos_AltaRecibeCargaEnLaAsignacion_ValidacionesYBaja()
    {
        using var fabrica = new WebApplicationFactory<Program>();
        using HttpClient http = fabrica.CreateClient();

        FlotaDto conNuevo = await Leer<FlotaDto>(await http.PostAsJsonAsync("/api/flota/vehiculos", new SolicitudVehiculo("cam-800", 800, "ALM-02")));
        await Leer<ResultadoPedidoDto>(await AltaPedido(http, 2, (700, "Express")));
        await http.PostAsync("/api/despacho/procesar", null);
        ResultadoAsignarDto asignacion = await Leer<ResultadoAsignarDto>(await http.PostAsync("/api/flota/asignar", null));

        Assert.Equal(4, conNuevo.Vehiculos.Length);
        Assert.Contains(asignacion.Asignaciones, a => a.Placa == "CAM-800" && a.PesoKg == 700);
        await Problema(await http.PostAsJsonAsync("/api/flota/vehiculos", new SolicitudVehiculo("CAM-800", 100, "ALM-01")), HttpStatusCode.Conflict, "ClaveDuplicadaException");
        JsonElement placa = await Problema(await http.PostAsJsonAsync("/api/flota/vehiculos", new SolicitudVehiculo("CAM800", 100, "ALM-01")), HttpStatusCode.BadRequest, "ArgumentException");
        await Problema(await http.PostAsJsonAsync("/api/flota/vehiculos", new SolicitudVehiculo("CAM-801", 0, "ALM-01")), HttpStatusCode.BadRequest, "ArgumentOutOfRangeException");
        await Problema(await http.DeleteAsync("/api/flota/vehiculos/CAM-800"), HttpStatusCode.Conflict, "ReglaDeNegocioException");
        await Problema(await http.DeleteAsync("/api/flota/vehiculos/ZZZ-000"), HttpStatusCode.NotFound, "ClaveNoEncontradaException");
        await Leer<FlotaDto>(await http.PostAsJsonAsync("/api/flota/vehiculos", new SolicitudVehiculo("VAN-777", 120, "ALM-01")));
        FlotaDto sinVan = await Leer<FlotaDto>(await http.DeleteAsync("/api/flota/vehiculos/van-777"));

        Assert.Equal("placa", placa.GetProperty("campo").GetString());
        Assert.DoesNotContain(sinVan.Vehiculos, v => v.Placa == "VAN-777");
        Assert.Equal(4, sinVan.Vehiculos.Length);
    }

    [Fact]
    public async Task Dashboard_ReflejaElAltaManualEnLosConteos()
    {
        using var fabrica = new WebApplicationFactory<Program>();
        using HttpClient http = fabrica.CreateClient();

        await Leer<ResultadoPedidoDto>(await AltaPedido(http, 1, (3, "Estandar")));
        DashboardDto d = await Leer<DashboardDto>(await http.GetAsync("/api/dashboard"));

        Assert.Equal(1, d.EnBuffer);
        Assert.Equal(1, Array.Find(d.PedidosPorEstado, e => e.Estado == "Registrado")!.Cantidad);
    }
}
