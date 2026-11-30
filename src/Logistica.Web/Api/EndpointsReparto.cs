using Logistica.Web.Dtos;
using Logistica.Web.Sesion;

namespace Logistica.Web.Api;

/// <summary>Endpoints /api/reparto: confirmar entrega y registrar entrega fallida (ambas deshacibles desde la auditoria).</summary>
public static class EndpointsReparto
{
    /// <summary>Registra POST /api/reparto/entregar/{folio} y POST /api/reparto/fallida/{folio}.</summary>
    /// <param name="app">Rutas.</param>
    /// <returns>Las mismas rutas.</returns>
    public static IEndpointRouteBuilder MapearReparto(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder grupo = app.MapGroup("/api/reparto");
        grupo.MapPost("/entregar/{folio:long}", (SesionDemo sesion, long folio) => sesion.EjecutarAsync(e => Entregar(e, folio)));
        grupo.MapPost("/fallida/{folio:long}", (SesionDemo sesion, long folio, SolicitudEntregaFallida? solicitud) =>
            sesion.EjecutarAsync(e => Fallida(e, folio, solicitud?.Motivo)));
        return app;
    }

    private static ResultadoFlotaDto Entregar(EstadoSesion estado, long folio)
    {
        estado.Sistema.Reparto.ConfirmarEntrega(folio);
        return new ResultadoFlotaDto(estado.Sistema.Auditoria.OperacionesParaDeshacer()[0], ConvertidorRed.Flota(estado));
    }

    private static ResultadoFlotaDto Fallida(EstadoSesion estado, long folio, string? motivo)
    {
        if (string.IsNullOrWhiteSpace(motivo))
        {
            throw new ArgumentException("Indique el motivo de la entrega fallida.", nameof(motivo));
        }

        estado.Sistema.Reparto.RegistrarEntregaFallida(folio, motivo);
        return new ResultadoFlotaDto(estado.Sistema.Auditoria.OperacionesParaDeshacer()[0], ConvertidorRed.Flota(estado));
    }
}
