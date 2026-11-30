namespace Logistica.Consola;

/// <summary>Tipo de buffer de recepcion elegido al iniciar.</summary>
public enum TipoBuffer
{
    /// <summary>ColaCircular de capacidad fija (con contrapresion).</summary>
    Estatico = 1,

    /// <summary>ColaEnlazada sin limite.</summary>
    Dinamico = 2,
}
