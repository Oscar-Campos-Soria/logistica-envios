namespace Logistica.Servicios.Comun;

/// <summary>Reloj real: devuelve la hora local del sistema. Es el UNICO lugar del codigo que usa <see cref="DateTime.Now"/>.</summary>
public sealed class RelojSistema : IReloj
{
    /// <summary>Instancia compartida (no tiene estado).</summary>
    public static RelojSistema Instancia { get; } = new();

    /// <inheritdoc/>
    public DateTime Ahora => DateTime.Now;
}
