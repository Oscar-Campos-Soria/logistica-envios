namespace Logistica.Dominio.Enumeraciones;

/// <summary>
/// Ciclo de vida de un pedido. Las transiciones permitidas estan en <see cref="Entidades.TransicionesPedido"/>.
/// Los valores van de 0 a 6 y se usan como indices de la matriz de transiciones.
/// </summary>
public enum EstadoPedido
{
    /// <summary>Capturado; esta en el buffer de recepcion.</summary>
    Registrado = 0,

    /// <summary>Procesado desde el buffer; espera en la cola de prioridad del despacho.</summary>
    EnColaDespacho = 1,

    /// <summary>Salio de la cola de despacho (o regreso de una entrega fallida); espera asignacion a un vehiculo.</summary>
    Despachado = 2,

    /// <summary>Cargado en un vehiculo.</summary>
    AsignadoAVehiculo = 3,

    /// <summary>El vehiculo salio a ruta con el pedido; termina Entregado o, si la entrega falla, vuelve a Despachado.</summary>
    EnRuta = 4,

    /// <summary>Entregado al cliente (terminal).</summary>
    Entregado = 5,

    /// <summary>Cancelado (terminal).</summary>
    Cancelado = 6,
}
