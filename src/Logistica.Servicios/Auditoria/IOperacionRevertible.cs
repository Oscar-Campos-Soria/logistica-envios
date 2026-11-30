namespace Logistica.Servicios.Auditoria;

/// <summary>
/// Operacion del patron COMMAND que sabe ejecutarse y revertirse. La ejecuta y la registra el
/// <see cref="ServicioAuditoria"/>, que puede deshacerla y rehacerla (rehacer = volver a llamar a <see cref="Ejecutar"/>).
/// </summary>
/// <remarks>
/// Contrato para mantener la auditoria consistente: si <see cref="Ejecutar"/> o <see cref="Revertir"/> lanzan una
/// excepcion, NO deben haber dejado cambios a medias (validar antes de modificar).
/// </remarks>
public interface IOperacionRevertible
{
    /// <summary>Descripcion legible para la bitacora (p. ej. "Despachar pedido 1001").</summary>
    string Descripcion { get; }

    /// <summary>Aplica la operacion.</summary>
    void Ejecutar();

    /// <summary>Deshace exactamente lo que hizo el ultimo <see cref="Ejecutar"/>.</summary>
    void Revertir();
}
