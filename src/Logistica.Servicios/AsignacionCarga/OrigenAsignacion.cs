namespace Logistica.Servicios.AsignacionCarga;

/// <summary>De donde toma el pedido una asignacion.</summary>
public enum OrigenAsignacion
{
    /// <summary>El frente de la cola de prioridad (se despacha y se carga en la misma operacion).</summary>
    ColaDespacho = 0,

    /// <summary>El primero de los despachados pendientes de carga (ya habia salido del monticulo).</summary>
    PendientesDeCarga = 1,
}
