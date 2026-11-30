using Logistica.Web.Sesion;

namespace Logistica.Web.Api;

/// <summary>Endpoint /api/dashboard: indicadores del tablero.</summary>
public static class EndpointsDashboard
{
    /// <summary>Registra GET /api/dashboard.</summary>
    /// <param name="app">Rutas.</param>
    /// <returns>Las mismas rutas.</returns>
    public static IEndpointRouteBuilder MapearDashboard(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/dashboard", (SesionDemo sesion) => sesion.EjecutarAsync(ConvertidorDtos.Dashboard));
        return app;
    }
}
