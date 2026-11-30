namespace Logistica.Estructuras.NoLineales.Arboles;

/// <summary>Una insercion de la traza del AVL.</summary>
/// <param name="NumeroPaso">Consecutivo desde 1.</param>
/// <param name="Clave">Clave insertada.</param>
/// <param name="Camino">Claves visitadas desde la raiz hasta el lugar de la insercion (vacio si el arbol estaba vacio).</param>
/// <param name="Rotaciones">Rotaciones que provoco (en una insercion del AVL, cero o una).</param>
/// <typeparam name="TClave">Tipo de la clave.</typeparam>
public sealed record PasoTrazaAvl<TClave>(int NumeroPaso, TClave Clave, TClave[] Camino, RotacionAvl<TClave>[] Rotaciones)
{
    /// <summary>Altura del arbol (niveles) despues de la insercion y del rebalanceo.</summary>
    public required int AlturaDespues { get; init; }
}
