using Logistica.Dominio.Entidades;
using Logistica.Web.Dtos;
using Logistica.Web.Sesion;

namespace Logistica.Web.Api;

/// <summary>Endpoints /api/pedidos (consulta con filtros, detalle, alta manual y cancelacion) y /api/guias/{guia}.</summary>
public static class EndpointsPedidos
{
    /// <summary>Registra GET /api/pedidos, GET /{folio}, POST, POST /{folio}/cancelar y GET /api/guias/{guia}.</summary>
    /// <param name="app">Rutas.</param>
    /// <returns>Las mismas rutas.</returns>
    public static IEndpointRouteBuilder MapearPedidos(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder grupo = app.MapGroup("/api/pedidos");
        grupo.MapGet("/", (SesionDemo sesion, string? estado, string? prioridad, string? texto) =>
            sesion.EjecutarAsync(e => ConvertidorAbc.Filtrar(e, estado, prioridad, texto)));
        grupo.MapGet("/{folio:long}", (SesionDemo sesion, long folio) => sesion.EjecutarAsync(e => ConvertidorAbc.Detalle(e, folio)));
        grupo.MapPost("/", async (SesionDemo sesion, SolicitudPedido solicitud) =>
        {
            ResultadoPedidoDto alta = await sesion.EjecutarAsync(e => Alta(e, solicitud)).ConfigureAwait(false);
            return Results.Created($"/api/pedidos/{alta.Pedido.Folio}", alta);
        });
        grupo.MapPost("/{folio:long}/cancelar", (SesionDemo sesion, long folio) => sesion.EjecutarAsync(e => EndpointsDespacho.Cancelar(e, folio)));
        app.MapGet("/api/guias/{guia}", (SesionDemo sesion, string guia) => sesion.EjecutarAsync(e => ConvertidorAbc.Guia(e, guia)));
        return app;
    }

    private static ResultadoPedidoDto Alta(EstadoSesion estado, SolicitudPedido solicitud)
    {
        ArgumentNullException.ThrowIfNull(solicitud);
        Pedido pedido = estado.RegistrarManual(solicitud.ClienteId, ConvertidorAbc.Paquetes(solicitud.Paquetes));
        return new ResultadoPedidoDto(ConvertidorDtos.Pedido(pedido), Array.ConvertAll(pedido.Paquetes(), p => p.NumeroGuia));
    }
}
