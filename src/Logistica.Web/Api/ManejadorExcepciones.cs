using System.Diagnostics;
using Logistica.Dominio.Excepciones;
using Logistica.Estructuras.Excepciones;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Logistica.Web.Api;

/// <summary>
/// Traduce las excepciones de dominio y de estructuras a ProblemDetails: 400 regla de negocio o argumento invalido,
/// 404 clave no encontrada, 409 estructura vacia, desbordada, clave duplicada o camino inexistente. Agrega <c>tipo</c> (la excepcion) y
/// <c>estructura</c> (la clase del proyecto que la lanzo) para que la interfaz los muestre.
/// </summary>
public sealed class ManejadorExcepciones : IExceptionHandler
{
    private readonly IProblemDetailsService _problemas;

    /// <summary>Crea el manejador.</summary>
    /// <param name="problemas">Servicio que escribe ProblemDetails.</param>
    public ManejadorExcepciones(IProblemDetailsService problemas)
    {
        _problemas = problemas;
    }

    /// <summary>Codigo HTTP de una excepcion conocida; <c>null</c> para las demas (quedan como 500).</summary>
    /// <param name="excepcion">Excepcion.</param>
    /// <returns>El codigo o <c>null</c>.</returns>
    public static int? EstadoHttp(Exception excepcion) => excepcion switch
    {
        BadHttpRequestException solicitud => solicitud.StatusCode,
        ClaveNoEncontradaException or ElementoNoEncontradoException => StatusCodes.Status404NotFound,
        EstructuraVaciaException or DesbordamientoException or ClaveDuplicadaException or CaminoInexistenteException => StatusCodes.Status409Conflict,
        DominioException or ArgumentException => StatusCodes.Status400BadRequest,
        _ => null,
    };

    /// <summary>Clase del proyecto (Logistica.*) mas cercana al punto donde se lanzo la excepcion.</summary>
    /// <param name="excepcion">Excepcion.</param>
    /// <returns>Nombre de la clase, sin argumentos genericos; vacio si no se encuentra.</returns>
    public static string Estructura(Exception excepcion)
    {
        foreach (StackFrame marco in new StackTrace(excepcion).GetFrames())
        {
            Type? tipo = marco.GetMethod()?.DeclaringType;
            while (tipo?.DeclaringType is not null && tipo.Name.Contains('<', StringComparison.Ordinal))
            {
                tipo = tipo.DeclaringType; // metodos anonimos y maquinas de estado generadas por el compilador
            }

            if (tipo?.Namespace?.StartsWith("Logistica.", StringComparison.Ordinal) == true)
            {
                int comilla = tipo.Name.IndexOf('`', StringComparison.Ordinal);
                return comilla < 0 ? tipo.Name : tipo.Name[..comilla];
            }
        }

        return string.Empty;
    }

    /// <summary>
    /// Mensaje de la excepcion en espanol: a las de argumento se les quita el sufijo que agrega .NET en ingles
    /// ("(Parameter 'x')" y "Actual value was ...").
    /// </summary>
    /// <param name="excepcion">Excepcion.</param>
    /// <returns>El mensaje.</returns>
    public static string Detalle(Exception excepcion)
    {
        ArgumentNullException.ThrowIfNull(excepcion);
        string mensaje = excepcion.Message;
        if (excepcion is ArgumentException { ParamName: not null } argumento)
        {
            int corte = mensaje.IndexOf($" (Parameter '{argumento.ParamName}')", StringComparison.Ordinal);
            mensaje = corte >= 0 ? mensaje[..corte] : mensaje;
        }

        return mensaje;
    }

    /// <inheritdoc/>
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        ArgumentNullException.ThrowIfNull(exception);
        if (EstadoHttp(exception) is not int estado)
        {
            return false;
        }

        httpContext.Response.StatusCode = estado;
        var problema = new ProblemDetails
        {
            Status = estado,
            Title = exception.GetType().Name,
            Detail = Detalle(exception),
        };
        problema.Extensions["tipo"] = exception.GetType().Name;
        problema.Extensions["estructura"] = Estructura(exception);
        return await _problemas.TryWriteAsync(new ProblemDetailsContext { HttpContext = httpContext, ProblemDetails = problema, Exception = exception })
            .ConfigureAwait(false);
    }
}
