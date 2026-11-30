using Logistica.Web.Dtos;
using Logistica.Web.Sesion;

namespace Logistica.Web.Api;

/// <summary>Endpoints /api/flota: carga de los vehiculos, asignacion de pendientes, recorridos e inicio y fin de ruta.</summary>
public static class EndpointsFlota
{
    /// <summary>Registra GET /api/flota, POST asignar, GET {placa}/recorrido y POST {placa}/iniciar-ruta y finalizar-ruta.</summary>
    /// <param name="app">Rutas.</param>
    /// <returns>Las mismas rutas.</returns>
    public static IEndpointRouteBuilder MapearFlota(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder grupo = app.MapGroup("/api/flota");
        grupo.MapGet("/", (SesionDemo sesion) => sesion.EjecutarAsync(ConvertidorRed.Flota));
        grupo.MapPost("/asignar", (SesionDemo sesion) => sesion.EjecutarAsync(e => ConvertidorRed.Asignacion(e.Sistema.Asignacion.AsignarPendientes(), e)));
        grupo.MapGet("/{placa}/recorrido", (SesionDemo sesion, string placa) => sesion.EjecutarAsync(e => ConvertidorRed.Recorrido(e, placa)));
        grupo.MapPost("/{placa}/iniciar-ruta", (SesionDemo sesion, string placa) => sesion.EjecutarAsync(e => IniciarRuta(e, placa)));
        grupo.MapPost("/{placa}/finalizar-ruta", (SesionDemo sesion, string placa) => sesion.EjecutarAsync(e => FinalizarRuta(e, placa)));
        return app;
    }

    private static ResultadoFlotaDto IniciarRuta(EstadoSesion estado, string placa)
    {
        estado.Sistema.Reparto.IniciarRuta(placa); // por la auditoria: se puede deshacer
        return new ResultadoFlotaDto(estado.Sistema.Auditoria.OperacionesParaDeshacer()[0], ConvertidorRed.Flota(estado));
    }

    private static ResultadoFlotaDto FinalizarRuta(EstadoSesion estado, string placa)
    {
        estado.Sistema.Reparto.FinalizarRuta(placa);
        return new ResultadoFlotaDto(estado.Sistema.Auditoria.OperacionesParaDeshacer()[0], ConvertidorRed.Flota(estado));
    }
}
