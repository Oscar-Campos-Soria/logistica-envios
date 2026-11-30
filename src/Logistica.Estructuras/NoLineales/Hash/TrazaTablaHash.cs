using System.Globalization;

namespace Logistica.Estructuras.NoLineales.Hash;

/// <summary>
/// Traza de insercion de la <see cref="TablaHash{TClave, TValor}"/>: por cada clave, su dispersion, la cubeta
/// (<c>dispersion &amp; (m - 1)</c>), si colisiono, la longitud de la cadena y si disparo un rehash de m a 2m.
/// </summary>
/// <remarks>
/// La tabla hace el rehash ANTES de insertar cuando n + 1 supera <see cref="TablaHash{TClave, TValor}.FactorCargaMaximo"/>
/// · m, asi que el indice se calcula con la m vigente al insertar. Tiempo O(k) promedio para k claves (mas el rehash
/// amortizado), espacio O(k).
/// </remarks>
public static class TrazaTablaHash
{
    /// <summary>Inserta las claves en una tabla nueva con FNV-1a y <paramref name="cubetasIniciales"/> cubetas.</summary>
    /// <param name="claves">Claves distintas, en orden de insercion.</param>
    /// <param name="cubetasIniciales">Cubetas iniciales: potencia de 2 mayor que 0.</param>
    /// <returns>Un paso por clave.</returns>
    /// <exception cref="ArgumentNullException">Si <paramref name="claves"/> es <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Si <paramref name="cubetasIniciales"/> no es positivo.</exception>
    /// <exception cref="ArgumentException">Si <paramref name="cubetasIniciales"/> no es potencia de 2.</exception>
    /// <exception cref="Excepciones.ClaveDuplicadaException">Si una clave se repite.</exception>
    public static PasoTrazaHash[] Insertar(string[] claves, int cubetasIniciales = 8)
    {
        ArgumentNullException.ThrowIfNull(claves);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(cubetasIniciales);
        if ((cubetasIniciales & (cubetasIniciales - 1)) != 0)
        {
            throw new ArgumentException($"Las cubetas iniciales deben ser potencia de 2 (recibido: {cubetasIniciales}).", nameof(cubetasIniciales));
        }

        return Insertar(new TablaHash<string, string>(cubetasIniciales), claves);
    }

    /// <summary>Inserta las claves en <paramref name="tabla"/> (valor = clave) y devuelve la traza.</summary>
    /// <param name="tabla">Tabla donde se inserta; queda con las claves nuevas (por ejemplo, para <see cref="TablaHash{TClave, TValor}.VisualizarCubetas"/>).</param>
    /// <param name="claves">Claves distintas, en orden de insercion.</param>
    /// <returns>Un paso por clave.</returns>
    /// <exception cref="ArgumentNullException">Si algun argumento es <c>null</c>.</exception>
    /// <exception cref="Excepciones.ClaveDuplicadaException">Si una clave ya existe.</exception>
    public static PasoTrazaHash[] Insertar(TablaHash<string, string> tabla, string[] claves)
    {
        ArgumentNullException.ThrowIfNull(tabla);
        ArgumentNullException.ThrowIfNull(claves);
        var pasos = new PasoTrazaHash[claves.Length];
        for (int i = 0; i < claves.Length; i++)
        {
            int cubetasAntes = tabla.CantidadCubetas;
            uint dispersion = tabla.DispersionDe(claves[i]);
            tabla.Agregar(claves[i], claves[i]);
            int indice = CubetasHash.IndiceDe(dispersion, tabla.CantidadCubetas);
            pasos[i] = new PasoTrazaHash
            {
                NumeroPaso = i + 1,
                Clave = claves[i],
                Dispersion = dispersion,
                Elementos = tabla.Contar,
                CubetasAntes = cubetasAntes,
                Cubetas = tabla.CantidadCubetas,
                Indice = indice,
                LongitudCadena = LongitudCadena(tabla, indice),
            };
        }

        return pasos;
    }

    /// <summary>Tabla de texto: paso | clave | dispersion | m | indice | colision | cadena | rehash.</summary>
    /// <remarks>Tiempo O(k), espacio O(k) del texto.</remarks>
    /// <param name="pasos">Traza.</param>
    /// <returns>La tabla.</returns>
    /// <exception cref="ArgumentNullException">Si <paramref name="pasos"/> es <c>null</c>.</exception>
    public static string FormatearTrazaHash(PasoTrazaHash[] pasos)
    {
        ArgumentNullException.ThrowIfNull(pasos);
        var filas = new string[pasos.Length][];
        for (int i = 0; i < pasos.Length; i++)
        {
            PasoTrazaHash p = pasos[i];
            filas[i] = new[]
            {
                p.NumeroPaso.ToString(CultureInfo.InvariantCulture),
                p.Clave,
                "0x" + p.Dispersion.ToString("X8", CultureInfo.InvariantCulture),
                p.Cubetas.ToString(CultureInfo.InvariantCulture),
                p.Indice.ToString(CultureInfo.InvariantCulture),
                p.Colision ? "si" : "no",
                p.LongitudCadena.ToString(CultureInfo.InvariantCulture),
                p.Rehash
                    ? $"{p.CubetasAntes} -> {p.Cubetas} (n/m = {p.FactorCargaAntes.ToString("0.###", CultureInfo.InvariantCulture)})"
                    : "-",
            };
        }

        return TablaTexto.Formatear(
            new[] { "Paso", "Clave", "Dispersion", "m", "Indice", "Colision", "Cadena", "Rehash" },
            filas,
            new[] { true, false, false, true, true, false, true, false });
    }

    private static int LongitudCadena(TablaHash<string, string> tabla, int indice)
    {
        int longitud = 0;
        for (NodoHash<string, string>? nodo = tabla.PrimeroDeCubeta(indice); nodo is not null; nodo = nodo.Siguiente)
        {
            longitud++;
        }

        return longitud;
    }
}
