namespace Logistica.Estructuras.NoLineales;

/// <summary>Tipo de paso de la traza del monticulo.</summary>
public enum TipoPasoMonticulo
{
    /// <summary>Se compararon las posiciones I y J.</summary>
    Comparar = 0,

    /// <summary>Se intercambiaron (conceptualmente) las posiciones I y J.</summary>
    Intercambiar = 1,
}
