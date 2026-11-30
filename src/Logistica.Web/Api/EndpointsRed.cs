using Logistica.Web.Dtos;
using Logistica.Web.Sesion;

namespace Logistica.Web.Api;

/// <summary>Endpoints /api/red y /api/rutas: mapa de la red y ruta minima con la traza de Dijkstra.</summary>
public static class EndpointsRed
{
    /// <summary>Registra GET /api/red y POST /api/rutas/calcular.</summary>
    /// <param name="app">Rutas.</param>
    /// <returns>Las mismas rutas.</returns>
    public static IEndpointRouteBuilder MapearRed(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/red", (SesionDemo sesion) => sesion.EjecutarAsync(e => ConvertidorRed.Red(e.Sistema.Red)));
        app.MapPost("/api/rutas/calcular", (SesionDemo sesion, SolicitudRuta solicitud) => sesion.EjecutarAsync(e => Calcular(e, solicitud)));
        return app;
    }

    private static ResultadoRutaDto Calcular(EstadoSesion estado, SolicitudRuta solicitud)
    {
        ArgumentNullException.ThrowIfNull(solicitud);
        ArgumentNullException.ThrowIfNull(solicitud.Origen, "origen");
        ArgumentNullException.ThrowIfNull(solicitud.Destino, "destino");
        return ConvertidorRed.Ruta(estado.Sistema.Ruteo.CalcularRuta(solicitud.Origen, solicitud.Destino, conTraza: true));
    }
}
