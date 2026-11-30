using Logistica.Estructuras.Excepciones;

namespace Logistica.Web.Red;

/// <summary>
/// Coordenadas fijas de los 18 nodos de la red de ejemplo dentro de una caja de 1000 x 700 (solo presentacion). Los
/// almacenes quedan al norte y al sur unidos por la troncal del borde derecho; los cuatro centros de acopio forman un
/// cuadrilatero central; cada domicilio queda junto a su acopio y DOM-12 (inaccesible) en la esquina inferior
/// izquierda. Con esta disposicion ninguna calle se cruza con otra.
/// </summary>
public static class DisposicionRed
{
    /// <summary>Ancho de la caja.</summary>
    public const double Ancho = 1000;

    /// <summary>Alto de la caja.</summary>
    public const double Alto = 700;

    private static readonly PosicionNodo[] Posiciones =
    {
        new("ALM-01", 880, 70),
        new("ALM-02", 880, 640),
        new("ACO-01", 390, 180),
        new("ACO-02", 620, 250),
        new("ACO-03", 620, 450),
        new("ACO-04", 390, 500),
        new("DOM-01", 240, 90),
        new("DOM-02", 190, 240),
        new("DOM-03", 760, 250),
        new("DOM-04", 800, 350),
        new("DOM-05", 750, 490),
        new("DOM-06", 720, 380),
        new("DOM-07", 830, 520),
        new("DOM-08", 270, 560),
        new("DOM-09", 490, 640),
        new("DOM-10", 170, 600),
        new("DOM-11", 310, 660),
        new("DOM-12", 110, 670),
    };

    /// <summary>Todas las posiciones.</summary>
    /// <remarks>Tiempo O(n), espacio O(n).</remarks>
    /// <returns>Arreglo nuevo.</returns>
    public static PosicionNodo[] Todas() => (PosicionNodo[])Posiciones.Clone();

    /// <summary>Posicion de un nodo por busqueda secuencial (son 18).</summary>
    /// <remarks>Tiempo O(n), espacio O(1).</remarks>
    /// <param name="codigo">Codigo del nodo.</param>
    /// <returns>La posicion.</returns>
    /// <exception cref="ArgumentNullException">Si el codigo es <c>null</c>.</exception>
    /// <exception cref="ClaveNoEncontradaException">Si el nodo no tiene posicion asignada.</exception>
    public static PosicionNodo Posicion(string codigo)
    {
        ArgumentNullException.ThrowIfNull(codigo);
        foreach (PosicionNodo posicion in Posiciones)
        {
            if (posicion.Codigo == codigo)
            {
                return posicion;
            }
        }

        throw new ClaveNoEncontradaException($"El nodo '{codigo}' no tiene posicion en el mapa.");
    }
}
