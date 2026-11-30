namespace Logistica.Estructuras.NoLineales.Hash;

/// <summary>Una insercion de la traza de la tabla hash.</summary>
public readonly record struct PasoTrazaHash
{
    /// <summary>Consecutivo desde 1.</summary>
    public required int NumeroPaso { get; init; }

    /// <summary>Clave insertada.</summary>
    public required string Clave { get; init; }

    /// <summary>Dispersion de 32 bits de la clave (FNV-1a con la tabla por defecto).</summary>
    public required uint Dispersion { get; init; }

    /// <summary>Elementos en la tabla despues de insertar (n).</summary>
    public required int Elementos { get; init; }

    /// <summary>Cubetas antes de insertar.</summary>
    public required int CubetasAntes { get; init; }

    /// <summary>Cubetas al insertar (m; el doble de <see cref="CubetasAntes"/> si hubo rehash).</summary>
    public required int Cubetas { get; init; }

    /// <summary>Cubeta donde quedo: <c>Dispersion &amp; (Cubetas - 1)</c>.</summary>
    public required int Indice { get; init; }

    /// <summary>Longitud de esa cadena justo despues de insertar.</summary>
    public required int LongitudCadena { get; init; }

    /// <summary>La cubeta ya tenia al menos una clave.</summary>
    public bool Colision => LongitudCadena > 1;

    /// <summary>La insercion disparo un rehash de <see cref="CubetasAntes"/> a <see cref="Cubetas"/>.</summary>
    public bool Rehash => Cubetas != CubetasAntes;

    /// <summary>n / m con las cubetas de antes: si supera el factor de carga maximo, provoca el rehash.</summary>
    public double FactorCargaAntes => (double)Elementos / CubetasAntes;
}
