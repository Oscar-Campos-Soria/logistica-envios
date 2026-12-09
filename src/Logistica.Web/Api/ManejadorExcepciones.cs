using System.Diagnostics;
using Logistica.Dominio.Excepciones;
using Logistica.Estructuras.Excepciones;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Logistica.Web.Api;

/// <summary>
/// Traduce las excepciones de dominio y de estructuras a ProblemDetails: 400 argumento invalido (campo mal capturado),
/// 404 clave no encontrada, 409 conflicto con el estado actual (regla de negocio o transicion de estado invalida,
/// estructura vacia o desbordada, clave duplicada, camino inexistente). Agrega <c>tipo</c> (la excepcion),
/// <c>estructura</c> (la clase del proyecto que la lanzo) y, en los 400, <c>campo</c> (el parametro invalido) para que la
/// interfaz los muestre.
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
        DominioException => StatusCodes.Status409Conflict,
        ArgumentException => StatusCodes.Status400BadRequest,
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
        if (exception is ArgumentException { ParamName: { Length: > 0 } campo })
        {
            problema.Extensions["campo"] = campo; // la interfaz muestra el mensaje bajo ese campo
        }
        return await _problemas.TryWriteAsync(new ProblemDetailsContext { HttpContext = httpContext, ProblemDetails = problema, Exception = exception })
            .ConfigureAwait(false);
    }
}
