namespace Logistica.Tests.Estructuras.Ordenamiento;

/// <summary>
/// Comparador de prueba que CUENTA las comparaciones y, si se supera un limite, lanza excepcion.
/// El limite convierte una degradacion a O(n^2) en una falla inmediata (en vez de una prueba que tarda minutos).
/// </summary>
public sealed class ComparadorContador<T> : IComparer<T>
{
    private readonly IComparer<T> _base;
    private readonly long _limite;

    public ComparadorContador(IComparer<T> comparadorBase, long limite = long.MaxValue)
    {
        _base = comparadorBase;
        _limite = limite;
    }

    public long Comparaciones { get; private set; }

    public int Compare(T? x, T? y)
    {
        Comparaciones++;
        if (Comparaciones > _limite)
        {
            throw new InvalidOperationException($"Se supero el limite de {_limite:N0} comparaciones: posible degradacion a O(n^2).");
        }

        return _base.Compare(x, y);
    }

    /// <summary>n * log2(n), con log2(1) tratado como 1 para que el limite nunca sea 0.</summary>
    public static double NLogN(int n) => n * Math.Max(1.0, Math.Log2(Math.Max(n, 2)));
}
