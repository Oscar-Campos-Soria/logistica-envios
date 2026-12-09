using Logistica.Dominio.Entidades;
using Logistica.Web.Dtos;
using Logistica.Web.Sesion;

namespace Logistica.Web.Api;

/// <summary>Endpoints /api/clientes: lista, consulta, alta, cambio y baja (no pasan por la auditoria: son un catalogo).</summary>
public static class EndpointsClientes
{
    /// <summary>Registra GET /api/clientes, GET /{id}, POST, PUT /{id} y DELETE /{id}.</summary>
    /// <param name="app">Rutas.</param>
    /// <returns>Las mismas rutas.</returns>
    public static IEndpointRouteBuilder MapearClientes(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder grupo = app.MapGroup("/api/clientes");
        grupo.MapGet("/", (SesionDemo sesion) => sesion.EjecutarAsync(ConvertidorAbc.Clientes));
        grupo.MapGet("/{id:int}", (SesionDemo sesion, int id) => sesion.EjecutarAsync(e => ConvertidorAbc.Cliente(e, e.Sistema.Clientes.Obtener(id))));
        grupo.MapPost("/", async (SesionDemo sesion, SolicitudCliente solicitud) =>
        {
            ClienteDto creado = await sesion.EjecutarAsync(e => ConvertidorAbc.Cliente(e, e.Sistema.Clientes.Agregar(Nombre(solicitud), Domicilio(solicitud))))
                .ConfigureAwait(false);
            return Results.Created($"/api/clientes/{creado.Id}", creado);
        });
        grupo.MapPut("/{id:int}", (SesionDemo sesion, int id, SolicitudCliente solicitud) =>
            sesion.EjecutarAsync(e => ConvertidorAbc.Cliente(e, e.Sistema.Clientes.Actualizar(id, Nombre(solicitud), Domicilio(solicitud)))));
        grupo.MapDelete("/{id:int}", async (SesionDemo sesion, int id) =>
        {
            await sesion.EjecutarAsync(e => Eliminar(e, id)).ConfigureAwait(false);
            return Results.NoContent();
        });
        return app;
    }

    private static Cliente Eliminar(EstadoSesion estado, int id)
    {
        Cliente cliente = estado.Sistema.Clientes.Obtener(id);
        estado.Sistema.Clientes.Eliminar(id);
        return cliente;
    }

    private static string Nombre(SolicitudCliente? solicitud) =>
        string.IsNullOrWhiteSpace(solicitud?.Nombre) ? throw new ArgumentException("El nombre es obligatorio.", "nombre") : solicitud.Nombre;

    private static string Domicilio(SolicitudCliente? solicitud) =>
        string.IsNullOrWhiteSpace(solicitud?.Domicilio) ? throw new ArgumentException("El domicilio es obligatorio.", "domicilio") : solicitud.Domicilio.Trim().ToUpperInvariant();
}
