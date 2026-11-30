namespace Logistica.Estructuras.NoLineales.Hash;

/// <summary>
/// Dispersion para cualquier tipo: toma el <c>GetHashCode</c> del comparador de igualdad
/// (por defecto <see cref="EqualityComparer{T}.Default"/>) y le aplica la mezcla final
/// <c>fmix32</c> de MurmurHash3 (efecto avalancha).
/// </summary>
/// <remarks>
/// <para>
/// Por que mezclar: la tabla elige la cubeta con <c>dispersion &amp; (cubetas - 1)</c>, es decir, usa solo
/// los bits BAJOS. Muchos <c>GetHashCode</c> de .NET son debiles en esos bits (p. ej. el de <c>int</c> es el
/// propio valor: los multiplos de 16 caerian todos en la cubeta 0 de una tabla de 16). <c>fmix32</c> hace
/// que cada bit de entrada afecte, con probabilidad cercana a 1/2, a cada bit de salida:
/// <c>h ^= h &gt;&gt; 16; h *= 0x85EBCA6B; h ^= h &gt;&gt; 13; h *= 0xC2B2AE35; h ^= h &gt;&gt; 16;</c>
/// </para>
/// <para>Tiempo O(1) + el costo de <c>GetHashCode</c> del tipo; espacio O(1).</para>
/// </remarks>
/// <typeparam name="T">Tipo de la clave.</typeparam>
public sealed class DispersionGenerica<T> : IFuncionDispersion<T>
{
    private readonly IEqualityComparer<T> _comparador;

    /// <summary>Crea la dispersion usando el <c>GetHashCode</c> del comparador indicado.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    /// <param name="comparador">
    /// Comparador de igualdad cuyo <c>GetHashCode</c> se mezclara; si es <c>null</c> se usa
    /// <see cref="EqualityComparer{T}.Default"/>. Debe ser el mismo comparador que usa la tabla.
    /// </param>
    public DispersionGenerica(IEqualityComparer<T>? comparador = null)
    {
        _comparador = comparador ?? EqualityComparer<T>.Default;
    }

    /// <summary>Devuelve <c>fmix32(GetHashCode(clave))</c>.</summary>
    /// <remarks>Tiempo O(1) + GetHashCode, espacio O(1).</remarks>
    /// <param name="clave">Clave no nula.</param>
    /// <returns>Dispersion de 32 bits.</returns>
    /// <exception cref="ArgumentNullException">Si <paramref name="clave"/> es <c>null</c>.</exception>
    public uint Dispersar(T clave)
    {
        if (clave is null)
        {
            throw new ArgumentNullException(nameof(clave));
        }

        return MezclaFinal(unchecked((uint)_comparador.GetHashCode(clave)));
    }

    /// <summary>Mezcla final <c>fmix32</c> de MurmurHash3 (Austin Appleby, dominio publico).</summary>
    /// <remarks>Tiempo O(1), espacio O(1). Es una biyeccion: no agrega colisiones.</remarks>
    /// <param name="h">Valor a mezclar.</param>
    /// <returns>Valor mezclado.</returns>
    public static uint MezclaFinal(uint h)
    {
        unchecked
        {
            h ^= h >> 16;
            h *= 0x85EBCA6B;
            h ^= h >> 13;
            h *= 0xC2B2AE35;
            h ^= h >> 16;
        }

        return h;
    }
}
