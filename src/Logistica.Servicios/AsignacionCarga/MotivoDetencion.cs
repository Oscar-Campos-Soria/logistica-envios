namespace Logistica.Servicios.AsignacionCarga;

/// <summary>Por que se detuvo <see cref="ServicioAsignacionCarga.AsignarPendientes"/>.</summary>
public enum MotivoDetencion
{
    /// <summary>Se asignaron (o rechazaron) todos los pedidos de la cola.</summary>
    ColaVacia = 0,

    /// <summary>El pedido del frente no cabe AHORA en ningun vehiculo; se dejo en la cola para no adelantarlo.</summary>
    NoCabeEnNingunVehiculo = 1,

    /// <summary>No hay vehiculos en la flota.</summary>
    SinVehiculos = 2,

    /// <summary>El historial de la auditoria esta lleno: no se pueden registrar mas operaciones.</summary>
    HistorialAuditoriaLleno = 3,
}
