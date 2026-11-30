namespace Logistica.Servicios.Catalogo;

/// <summary>Metricas de los indices del catalogo.</summary>
/// <param name="Paquetes">Paquetes registrados (n).</param>
/// <param name="Cubetas">Cubetas de la tabla hash (m).</param>
/// <param name="CubetasOcupadas">Cubetas con al menos un paquete.</param>
/// <param name="FactorCarga">n / m.</param>
/// <param name="LongitudMaximaCadena">Cadena mas larga de la tabla hash (peor busqueda actual).</param>
/// <param name="TotalRehashes">Veces que la tabla duplico sus cubetas.</param>
/// <param name="AlturaAvl">Altura del arbol AVL (niveles).</param>
public readonly record struct MetricasCatalogo(
    int Paquetes, int Cubetas, int CubetasOcupadas, double FactorCarga, int LongitudMaximaCadena, int TotalRehashes, int AlturaAvl);
