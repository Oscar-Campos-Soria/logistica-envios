using Logistica.Dominio.Enumeraciones;

namespace Logistica.Dominio.Entidades;

/// <summary>
/// Clave de orden del despacho. Compara en este orden: (1) <see cref="Prioridad"/> (Express = 0 antes que
/// Estandar = 1); (2) <see cref="FechaRegistro"/> (el mas antiguo primero); (3) <see cref="Folio"/> (desempate final).
/// </summary>
/// <remarks>
/// Como el folio es unico, el orden es TOTAL y DETERMINISTA: no depende del orden en que los pedidos entraron a la
/// cola. Gracias a eso, deshacer un despacho y reencolar el pedido lo devuelve exactamente a la misma posicion
/// relativa que tenia. Comparar es O(1).
/// </remarks>
/// <param name="Prioridad">Prioridad del pedido.</param>
/// <param name="FechaRegistro">Fecha de registro del pedido.</param>
/// <param name="Folio">Folio del pedido.</param>
public readonly record struct ClavePrioridadDespacho(Prioridad Prioridad, DateTime FechaRegistro, long Folio)
    : IComparable<ClavePrioridadDespacho>
{
    /// <summary>Construye la clave de un pedido.</summary>
    /// <param name="pedido">Pedido.</param>
    /// <returns>La clave (prioridad, fecha, folio) del pedido.</returns>
    /// <exception cref="ArgumentNullException">Si el pedido es <c>null</c>.</exception>
    public static ClavePrioridadDespacho De(Pedido pedido)
    {
        ArgumentNullException.ThrowIfNull(pedido);
        return new ClavePrioridadDespacho(pedido.Prioridad, pedido.FechaRegistro, pedido.Folio);
    }

    /// <summary>Compara por prioridad, luego fecha y luego folio.</summary>
    /// <param name="other">Otra clave.</param>
    /// <returns>Negativo si esta clave se despacha antes; positivo si despues; 0 si son iguales.</returns>
    public int CompareTo(ClavePrioridadDespacho other)
    {
        int porPrioridad = ((int)Prioridad).CompareTo((int)other.Prioridad);
        if (porPrioridad != 0)
        {
            return porPrioridad;
        }

        int porFecha = FechaRegistro.CompareTo(other.FechaRegistro);
        return porFecha != 0 ? porFecha : Folio.CompareTo(other.Folio);
    }

    /// <summary>Indica si <paramref name="izquierda"/> se despacha antes que <paramref name="derecha"/>.</summary>
    /// <param name="izquierda">Primera clave.</param>
    /// <param name="derecha">Segunda clave.</param>
    /// <returns><c>true</c> si va antes.</returns>
    public static bool operator <(ClavePrioridadDespacho izquierda, ClavePrioridadDespacho derecha) => izquierda.CompareTo(derecha) < 0;

    /// <summary>Indica si <paramref name="izquierda"/> se despacha despues que <paramref name="derecha"/>.</summary>
    /// <param name="izquierda">Primera clave.</param>
    /// <param name="derecha">Segunda clave.</param>
    /// <returns><c>true</c> si va despues.</returns>
    public static bool operator >(ClavePrioridadDespacho izquierda, ClavePrioridadDespacho derecha) => izquierda.CompareTo(derecha) > 0;

    /// <summary>Indica si <paramref name="izquierda"/> va antes o en la misma posicion que <paramref name="derecha"/>.</summary>
    /// <param name="izquierda">Primera clave.</param>
    /// <param name="derecha">Segunda clave.</param>
    /// <returns><c>true</c> si no va despues.</returns>
    public static bool operator <=(ClavePrioridadDespacho izquierda, ClavePrioridadDespacho derecha) => izquierda.CompareTo(derecha) <= 0;

    /// <summary>Indica si <paramref name="izquierda"/> va despues o en la misma posicion que <paramref name="derecha"/>.</summary>
    /// <param name="izquierda">Primera clave.</param>
    /// <param name="derecha">Segunda clave.</param>
    /// <returns><c>true</c> si no va antes.</returns>
    public static bool operator >=(ClavePrioridadDespacho izquierda, ClavePrioridadDespacho derecha) => izquierda.CompareTo(derecha) >= 0;
}
