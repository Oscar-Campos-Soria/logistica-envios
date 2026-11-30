namespace Logistica.Estructuras.NoLineales.Hash;

/// <summary>Eleccion de la funcion de dispersion cuando el usuario de <see cref="TablaHash{TClave, TValor}"/> no indica una.</summary>
/// <remarks>Tiempo O(1), espacio O(1).</remarks>
internal static class DispersionPorDefecto
{
    /// <summary>
    /// <see cref="DispersionFnv1a"/> para <c>string</c> con la igualdad por defecto (ordinal); en cualquier otro caso
    /// <see cref="DispersionGenerica{T}"/> sobre el comparador de igualdad, para que dispersion e igualdad sean coherentes.
    /// </summary>
    public static IFuncionDispersion<TClave> Crear<TClave>(IEqualityComparer<TClave>? comparadorIgualdad)
        where TClave : notnull
    {
        bool igualdadPorDefecto = comparadorIgualdad is null
            || ReferenceEquals(comparadorIgualdad, EqualityComparer<TClave>.Default);
        if (typeof(TClave) == typeof(string) && igualdadPorDefecto)
        {
            return (IFuncionDispersion<TClave>)(object)new DispersionFnv1a();
        }

        return new DispersionGenerica<TClave>(comparadorIgualdad);
    }
}
