namespace Logistica.Estructuras.NoLineales.Hash;

/// <summary>
/// Politica de dimensionamiento de las cubetas de <see cref="TablaHash{TClave, TValor}"/>: el numero de cubetas es
/// siempre potencia de 2, asi el indice se obtiene con una mascara de bits en lugar de un modulo.
/// </summary>
/// <remarks>Todas las operaciones son O(1), salvo <see cref="SiguientePotenciaDeDos"/> que es O(log valor).</remarks>
internal static class CubetasHash
{
    /// <summary>Cubeta de una dispersion: <c>dispersion mod cubetas</c> calculado como <c>dispersion &amp; (cubetas - 1)</c>. O(1).</summary>
    public static int IndiceDe(uint dispersion, int cubetas) => (int)(dispersion & (uint)(cubetas - 1));

    /// <summary>Numero de pares a partir del cual se duplica la tabla (cubetas · factor de carga maximo). O(1).</summary>
    public static int Umbral(int cubetas) => (int)(cubetas * TablaHash<int, int>.FactorCargaMaximo);

    /// <summary>Menor potencia de 2 mayor o igual que <paramref name="valor"/> (1 si es menor o igual a 1). O(log valor).</summary>
    public static int SiguientePotenciaDeDos(int valor)
    {
        int potencia = 1;
        while (potencia < valor)
        {
            potencia <<= 1;
        }

        return potencia;
    }
}
