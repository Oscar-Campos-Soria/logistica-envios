namespace Logistica.Servicios.Auditoria;

/// <summary>Entrada inmutable de la bitacora (traza transaccional).</summary>
/// <param name="Numero">Consecutivo desde 1.</param>
/// <param name="Fecha">Momento del evento, segun el reloj inyectado.</param>
/// <param name="Tipo">Ejecutar, Deshacer o Rehacer.</param>
/// <param name="Descripcion">Descripcion de la operacion.</param>
public readonly record struct RegistroAuditoria(int Numero, DateTime Fecha, TipoRegistroAuditoria Tipo, string Descripcion);
