using Logistica.Dominio.Entidades;
using Logistica.Estructuras.NoLineales;
using Logistica.Servicios.Auditoria;
using Logistica.Web.Dtos;
using Logistica.Web.Sesion;

namespace Logistica.Web.Api;

/// <summary>Endpoints /api/despacho: buffer de recepcion, monticulo de despacho y sus trazas.</summary>
public static class EndpointsDespacho
{
    /// <summary>Maximo de pedidos por solicitud de generar.</summary>
    public const int MaximoGenerar = 100;

    /// <summary>Registra GET /api/despacho y POST generar, procesar, despachar y cancelar/{folio}.</summary>
    /// <param name="app">Rutas.</param>
    /// <returns>Las mismas rutas.</returns>
    public static IEndpointRouteBuilder MapearDespacho(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder grupo = app.MapGroup("/api/despacho");
        grupo.MapGet("/", (SesionDemo sesion) => sesion.EjecutarAsync(ConvertidorDtos.Despacho));
        grupo.MapPost("/generar", (SesionDemo sesion, SolicitudGenerar solicitud) => sesion.EjecutarAsync(e => Generar(e, solicitud)));
        grupo.MapPost("/procesar", (SesionDemo sesion) => sesion.EjecutarAsync(Procesar));
        grupo.MapPost("/despachar", (SesionDemo sesion) => sesion.EjecutarAsync(Despachar));
        grupo.MapPost("/cancelar/{folio:long}", (SesionDemo sesion, long folio) => sesion.EjecutarAsync(e => Cancelar(e, folio)));
        return app;
    }

    private static ResultadoGenerarDto Generar(EstadoSesion estado, SolicitudGenerar solicitud)
    {
        ArgumentNullException.ThrowIfNull(solicitud);
        if (solicitud.Cantidad < 1 || solicitud.Cantidad > MaximoGenerar)
        {
            throw new ArgumentOutOfRangeException(
                nameof(solicitud), solicitud.Cantidad, $"La cantidad de pedidos debe estar entre 1 y {MaximoGenerar} (recibida: {solicitud.Cantidad}).");
        }
        int generados = estado.GenerarPedidos(solicitud.Cantidad);
        return new ResultadoGenerarDto(generados, ConvertidorDtos.Despacho(estado));
    }

    private static ResultadoProcesarDto Procesar(EstadoSesion estado)
    {
        using GrabacionMonticulo<Pedido, ClavePrioridadDespacho> grabacion = estado.Sistema.Despacho.GrabarMonticulo();
        int procesados = estado.Sistema.Despacho.ProcesarRecepcion();
        return new ResultadoProcesarDto(procesados, ConvertidorDtos.Trazas(grabacion.Operaciones()), ConvertidorDtos.Despacho(estado));
    }

    private static ResultadoDespacharDto Despachar(EstadoSesion estado)
    {
        using GrabacionMonticulo<Pedido, ClavePrioridadDespacho> grabacion = estado.Sistema.Despacho.GrabarMonticulo();
        var operacion = new OperacionDespachar(estado.Sistema.Despacho);
        estado.Sistema.Auditoria.Ejecutar(operacion);
        return new ResultadoDespacharDto(
            ConvertidorDtos.Pedido(operacion.PedidoDespachado!), ConvertidorDtos.Trazas(grabacion.Operaciones()), ConvertidorDtos.Despacho(estado));
    }

    /// <summary>Cancela un pedido por la auditoria (deshacible); lo reutiliza POST /api/pedidos/{folio}/cancelar.</summary>
    /// <param name="estado">Sesion.</param>
    /// <param name="folio">Folio.</param>
    /// <returns>El pedido cancelado y el estado del despacho.</returns>
    internal static ResultadoCancelarDto Cancelar(EstadoSesion estado, long folio)
    {
        estado.Sistema.Auditoria.Ejecutar(new OperacionCancelarPedido(estado.Sistema.Despacho, folio));
        return new ResultadoCancelarDto(ConvertidorDtos.Pedido(estado.Pedido(folio)), ConvertidorDtos.Despacho(estado));
    }
}
