namespace Logistica.Servicios.Auditoria;

/// <summary>Tipo de evento registrado en la bitacora de auditoria.</summary>
public enum TipoRegistroAuditoria
{
    /// <summary>Se ejecuto una operacion nueva.</summary>
    Ejecutar = 0,

    /// <summary>Se deshizo una operacion.</summary>
    Deshacer = 1,

    /// <summary>Se rehizo una operacion deshecha.</summary>
    Rehacer = 2,
}

/// <summary>Entrada inmutable de la bitacora (traza transaccional).</summary>
/// <param name="Numero">Consecutivo desde 1.</param>
/// <param name="Fecha">Momento del evento, segun el reloj inyectado.</param>
/// <param name="Tipo">Ejecutar, Deshacer o Rehacer.</param>
/// <param name="Descripcion">Descripcion de la operacion.</param>
public readonly record struct RegistroAuditoria(int Numero, DateTime Fecha, TipoRegistroAuditoria Tipo, string Descripcion);

/// <summary>Operacion apilada en el historial de deshacer/rehacer, con el momento en que se ejecuto.</summary>
/// <param name="Operacion">Operacion revertible.</param>
/// <param name="FechaEjecucion">Momento de su ultima ejecucion.</param>
internal sealed record RegistroOperacion(IOperacionRevertible Operacion, DateTime FechaEjecucion);
