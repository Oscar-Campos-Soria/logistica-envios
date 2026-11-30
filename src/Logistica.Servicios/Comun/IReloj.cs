namespace Logistica.Servicios.Comun;

/// <summary>
/// Fuente de la fecha y hora actuales. Se inyecta en los servicios para que las pruebas sean deterministas
/// (en pruebas se usa un reloj fijo). Ningun codigo fuera de <see cref="RelojSistema"/> debe leer la hora del sistema.
/// </summary>
public interface IReloj
{
    /// <summary>Fecha y hora actuales.</summary>
    DateTime Ahora { get; }
}
