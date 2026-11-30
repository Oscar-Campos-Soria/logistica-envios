using Logistica.Servicios.Auditoria;
using Logistica.Web.Dtos;
using Logistica.Web.Sesion;

namespace Logistica.Web.Api;

/// <summary>Endpoints /api/auditoria: pilas de deshacer y rehacer y bitacora.</summary>
public static class EndpointsAuditoria
{
    /// <summary>Registra GET /api/auditoria y POST deshacer y rehacer.</summary>
    /// <param name="app">Rutas.</param>
    /// <returns>Las mismas rutas.</returns>
    public static IEndpointRouteBuilder MapearAuditoria(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder grupo = app.MapGroup("/api/auditoria");
        grupo.MapGet("/", (SesionDemo sesion) => sesion.EjecutarAsync(ConvertidorDtos.Auditoria));
        grupo.MapPost("/deshacer", (SesionDemo sesion) => sesion.EjecutarAsync(e => Mover(e, "deshacer", e.Sistema.Auditoria.Deshacer)));
        grupo.MapPost("/rehacer", (SesionDemo sesion) => sesion.EjecutarAsync(e => Mover(e, "rehacer", e.Sistema.Auditoria.Rehacer)));
        return app;
    }

    private static ResultadoAuditoriaDto Mover(EstadoSesion estado, string accion, Func<IOperacionRevertible> mover)
    {
        IOperacionRevertible operacion = mover();
        return new ResultadoAuditoriaDto(accion, operacion.Descripcion, ConvertidorDtos.Auditoria(estado));
    }
}
