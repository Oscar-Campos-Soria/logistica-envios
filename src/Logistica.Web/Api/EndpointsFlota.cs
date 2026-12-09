using Logistica.Web.Dtos;
using Logistica.Web.Sesion;

namespace Logistica.Web.Api;

/// <summary>Endpoints /api/flota: carga de los vehiculos, asignacion de pendientes, recorridos e inicio y fin de ruta.</summary>
public static class EndpointsFlota
{
    /// <summary>
    /// Registra GET /api/flota, POST asignar, GET {placa}/recorrido, POST {placa}/iniciar-ruta y finalizar-ruta, y el alta
    /// (POST /vehiculos) y la baja (DELETE /vehiculos/{placa}) de vehiculos, que no pasan por la auditoria (son un catalogo).
    /// </summary>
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
        grupo.MapPost("/vehiculos", (SesionDemo sesion, SolicitudVehiculo solicitud) => sesion.EjecutarAsync(e => AgregarVehiculo(e, solicitud)));
        grupo.MapDelete("/vehiculos/{placa}", (SesionDemo sesion, string placa) => sesion.EjecutarAsync(e => EliminarVehiculo(e, placa)));
        return app;
    }

    private static FlotaDto AgregarVehiculo(EstadoSesion estado, SolicitudVehiculo solicitud)
    {
        ArgumentNullException.ThrowIfNull(solicitud);
        if (string.IsNullOrWhiteSpace(solicitud.Base))
        {
            throw new ArgumentException("La base es obligatoria (un almacen central).", "base");
        }

        estado.Sistema.Vehiculos.Agregar(solicitud.Placa ?? string.Empty, solicitud.CapacidadKg, solicitud.Base ?? string.Empty);
        return ConvertidorRed.Flota(estado);
    }

    private static FlotaDto EliminarVehiculo(EstadoSesion estado, string placa)
    {
        estado.Sistema.Vehiculos.Eliminar(placa);
        return ConvertidorRed.Flota(estado);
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
