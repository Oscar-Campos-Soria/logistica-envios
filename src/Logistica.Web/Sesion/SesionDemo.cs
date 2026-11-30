using Logistica.Servicios.Composicion;

namespace Logistica.Web.Sesion;

/// <summary>
/// Sesion unica de la version web (singleton). ASP.NET atiende peticiones en paralelo y las estructuras no son seguras
/// para hilos, asi que todo acceso pasa por un <see cref="SemaphoreSlim"/> de un solo lugar: una operacion a la vez.
/// </summary>
public sealed class SesionDemo : IDisposable
{
    private readonly SemaphoreSlim _candado = new(1, 1);
    private EstadoSesion _estado = EstadoSesion.Crear(SistemaLogistica.SemillaPorDefecto, estatico: true);

    /// <summary>Ejecuta <paramref name="accion"/> con acceso exclusivo al estado.</summary>
    /// <typeparam name="T">Tipo de la respuesta.</typeparam>
    /// <param name="accion">Operacion sobre el estado.</param>
    /// <returns>Lo que devuelve la accion (sus excepciones se propagan).</returns>
    public async Task<T> EjecutarAsync<T>(Func<EstadoSesion, T> accion)
    {
        ArgumentNullException.ThrowIfNull(accion);
        await _candado.WaitAsync().ConfigureAwait(false);
        try
        {
            return accion(_estado);
        }
        finally
        {
            _candado.Release();
        }
    }

    /// <summary>Reemplaza el estado por uno nuevo precargado.</summary>
    /// <param name="semilla">Semilla (por defecto la de siempre).</param>
    /// <param name="buffer">"estatico" (por defecto) o "dinamico".</param>
    /// <returns>El estado nuevo, ya publicado.</returns>
    /// <exception cref="ArgumentException">Si el tipo de buffer no es valido.</exception>
    public Task<EstadoSesion> ReiniciarAsync(int? semilla, string? buffer)
    {
        bool estatico = buffer switch
        {
            null or "" or "estatico" => true,
            "dinamico" => false,
            _ => throw new ArgumentException($"Tipo de buffer desconocido: '{buffer}' (use estatico o dinamico).", nameof(buffer)),
        };
        return EjecutarAsync(_ => _estado = EstadoSesion.Crear(semilla ?? SistemaLogistica.SemillaPorDefecto, estatico));
    }

    /// <summary>Libera el semaforo.</summary>
    public void Dispose() => _candado.Dispose();
}
