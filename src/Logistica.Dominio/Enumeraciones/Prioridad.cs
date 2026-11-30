namespace Logistica.Dominio.Enumeraciones;

/// <summary>
/// Prioridad de servicio de un paquete o pedido. Regla: MENOR valor numerico = MAS urgente; asi la cola de
/// prioridad minima del despacho atiende primero los <see cref="Express"/> sin necesidad de un comparador invertido.
/// </summary>
public enum Prioridad
{
    /// <summary>Entrega urgente (se despacha antes que cualquier pedido estandar).</summary>
    Express = 0,

    /// <summary>Entrega normal.</summary>
    Estandar = 1,
}
