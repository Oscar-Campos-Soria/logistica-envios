namespace Logistica.Benchmark.Infraestructura;

/// <summary>
/// Envoltura que CUENTA comparaciones (orden e igualdad) mientras <see cref="Activo"/> es <c>true</c>. Se usa en todas las
/// estructuras medidas: se activa solo en la corrida de calentamiento (para contar) y se apaga en las repeticiones
/// cronometradas. Asi todas pagan la misma indireccion extra y el conteo no infla los tiempos.
/// </summary>
/// <typeparam name="T">Tipo comparado.</typeparam>
public sealed class ComparadorContador<T> : IComparer<T>, IEqualityComparer<T>
{
    private readonly IComparer<T> _orden;
    private readonly IEqualityComparer<T> _igualdad;

    /// <summary>Crea el contador.</summary>
    /// <param name="orden">Comparador de orden real.</param>
    /// <param name="igualdad">Comparador de igualdad real (para tablas hash); por defecto el del tipo.</param>
    public ComparadorContador(IComparer<T> orden, IEqualityComparer<T>? igualdad = null)
    {
        _orden = orden ?? throw new ArgumentNullException(nameof(orden));
        _igualdad = igualdad ?? EqualityComparer<T>.Default;
    }

    /// <summary>Si es <c>true</c>, cada comparacion incrementa <see cref="Comparaciones"/>.</summary>
    public bool Activo { get; set; }

    /// <summary>Comparaciones contadas mientras estuvo activo.</summary>
    public long Comparaciones { get; private set; }

    /// <summary>Pone el contador en cero y lo activa.</summary>
    public void IniciarConteo()
    {
        Comparaciones = 0;
        Activo = true;
    }

    /// <inheritdoc/>
    public int Compare(T? x, T? y)
    {
        if (Activo)
        {
            Comparaciones++;
        }

        return _orden.Compare(x, y);
    }

    /// <inheritdoc/>
    public bool Equals(T? x, T? y)
    {
        if (Activo)
        {
            Comparaciones++;
        }

        return _igualdad.Equals(x, y);
    }

    /// <inheritdoc/>
    public int GetHashCode(T obj) => _igualdad.GetHashCode(obj!);
}
