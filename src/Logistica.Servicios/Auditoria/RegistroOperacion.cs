namespace Logistica.Servicios.Auditoria;

/// <summary>Operacion apilada en el historial de deshacer/rehacer, con el momento en que se ejecuto.</summary>
/// <param name="Operacion">Operacion revertible.</param>
/// <param name="FechaEjecucion">Momento de su ultima ejecucion.</param>
internal sealed record RegistroOperacion(IOperacionRevertible Operacion, DateTime FechaEjecucion);
