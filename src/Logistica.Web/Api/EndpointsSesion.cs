using Logistica.Web.Dtos;
using Logistica.Web.Sesion;

namespace Logistica.Web.Api;

/// <summary>Endpoints /api/sesion: parametros y reinicio de la sesion de demostracion.</summary>
public static class EndpointsSesion
{
    /// <summary>Registra GET /api/sesion y POST /api/sesion/reiniciar.</summary>
    /// <param name="app">Rutas.</param>
    /// <returns>Las mismas rutas.</returns>
    public static IEndpointRouteBuilder MapearSesion(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder grupo = app.MapGroup("/api/sesion");
        grupo.MapGet("/", (SesionDemo sesion) => sesion.EjecutarAsync(ConvertidorDtos.Sesion));
        grupo.MapPost("/reiniciar", async (SesionDemo sesion, SolicitudReinicio? solicitud) =>
            ConvertidorDtos.Sesion(await sesion.ReiniciarAsync(solicitud?.Semilla, solicitud?.Buffer).ConfigureAwait(false)));
        return app;
    }
}
