namespace Logistica.Estructuras.NoLineales.Hash;

/// <summary>
/// Dispersion FNV-1a de 32 bits (Fowler-Noll-Vo, variante 1a) escrita a mano para cadenas.
/// Es la funcion por defecto de la <see cref="TablaHash{TClave, TValor}"/> cuando la clave es <c>string</c>
/// (p. ej. numeros de guia).
/// </summary>
/// <remarks>
/// <para>Algoritmo, por cada byte <c>b</c> de la entrada: <c>h = (h XOR b) * PrimoFnv</c>, partiendo de <c>h = BaseDesplazamiento</c>.</para>
/// <para>
/// Constantes oficiales de FNV de 32 bits:
/// <c>BaseDesplazamiento</c> (offset basis) = 2166136261 (0x811C9DC5), que es el FNV-0 de la cadena
/// "chongo &lt;Landon Curt Noll&gt; /\../\" y evita que la entrada vacia disperse a 0;
/// <c>PrimoFnv</c> (FNV prime) = 16777619 (0x01000193 = 2^24 + 2^8 + 0x93), primo elegido para que la
/// multiplicacion reparta cada bit de entrada hacia los bits altos.
/// La multiplicacion es modulo 2^32 (desbordamiento intencional en contexto <c>unchecked</c>).
/// </para>
/// <para>
/// Cada <c>char</c> (unidad UTF-16) se procesa como DOS bytes, primero el bajo y luego el alto
/// (equivale a aplicar FNV-1a a la codificacion UTF-16LE de la cadena), para que caracteres que solo
/// difieren en el byte alto (acentos, n con tilde, etc.) no colisionen.
/// </para>
/// <para>Tiempo O(L), con L = longitud de la cadena; espacio O(1).</para>
/// <para>Coherente con la igualdad ordinal de <c>string</c> (la igualdad por defecto).</para>
/// </remarks>
public sealed class DispersionFnv1a : IFuncionDispersion<string>
{
    /// <summary>FNV offset basis de 32 bits: 2166136261 (0x811C9DC5).</summary>
    public const uint BaseDesplazamiento = 2166136261;

    /// <summary>FNV prime de 32 bits: 16777619 (0x01000193).</summary>
    public const uint PrimoFnv = 16777619;

    /// <summary>Calcula FNV-1a de 32 bits sobre los bytes UTF-16LE de la cadena.</summary>
    /// <remarks>Tiempo O(L), espacio O(1).</remarks>
    /// <param name="clave">Cadena no nula.</param>
    /// <returns>Dispersion de 32 bits.</returns>
    /// <exception cref="ArgumentNullException">Si <paramref name="clave"/> es <c>null</c>.</exception>
    public uint Dispersar(string clave)
    {
        ArgumentNullException.ThrowIfNull(clave);
        uint h = BaseDesplazamiento;
        unchecked
        {
            for (int i = 0; i < clave.Length; i++)
            {
                char c = clave[i];
                h = (h ^ (byte)c) * PrimoFnv;
                h = (h ^ (byte)(c >> 8)) * PrimoFnv;
            }
        }

        return h;
    }
}
