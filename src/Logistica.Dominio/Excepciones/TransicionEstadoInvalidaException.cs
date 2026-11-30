using Logistica.Dominio.Enumeraciones;

namespace Logistica.Dominio.Excepciones;

/// <summary>Se pidio un cambio de estado de pedido que la matriz de transiciones no permite.</summary>
public sealed class TransicionEstadoInvalidaException : DominioException
{
    /// <summary>Crea la excepcion para la transicion rechazada.</summary>
    /// <param name="folio">Folio del pedido.</param>
    /// <param name="desde">Estado actual.</param>
    /// <param name="hacia">Estado pedido.</param>
    public TransicionEstadoInvalidaException(long folio, EstadoPedido desde, EstadoPedido hacia)
        : base($"El pedido {folio} no puede pasar de {desde} a {hacia}.")
    {
        Folio = folio;
        Desde = desde;
        Hacia = hacia;
    }

    /// <summary>Folio del pedido.</summary>
    public long Folio { get; }

    /// <summary>Estado en el que estaba el pedido.</summary>
    public EstadoPedido Desde { get; }

    /// <summary>Estado al que se intento pasar.</summary>
    public EstadoPedido Hacia { get; }
}
