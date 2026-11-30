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

    /// <summary>Se vacio el historial: las operaciones quedaron confirmadas (ya no se pueden deshacer ni rehacer).</summary>
    VaciarHistorial = 3,
}
