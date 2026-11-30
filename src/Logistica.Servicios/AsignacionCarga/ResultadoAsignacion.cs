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

/// <summary>Un pedido asignado a un vehiculo.</summary>
/// <param name="Folio">Folio del pedido.</param>
/// <param name="Placa">Placa del vehiculo.</param>
/// <param name="PesoKg">Peso del pedido.</param>
/// <param name="Origen">Si venia de la cola de prioridad o de los despachados pendientes de carga.</param>
public readonly record struct AsignacionPedido(long Folio, string Placa, double PesoKg, OrigenAsignacion Origen);

/// <summary>Un pedido rechazado (cancelado) porque nunca cabra en la flota.</summary>
/// <param name="Folio">Folio del pedido.</param>
/// <param name="PesoKg">Peso del pedido.</param>
/// <param name="Motivo">Explicacion.</param>
public readonly record struct PedidoRechazado(long Folio, double PesoKg, string Motivo);

/// <summary>Resultado de una corrida de asignacion. Inmutable: los arreglos se entregan como copia.</summary>
public sealed class ResultadoAsignacion
{
    private readonly AsignacionPedido[] _asignaciones;
    private readonly PedidoRechazado[] _rechazados;

    internal ResultadoAsignacion(AsignacionPedido[] asignaciones, PedidoRechazado[] rechazados, MotivoDetencion motivo, long? folioDetenido, string descripcion)
    {
        _asignaciones = asignaciones;
        _rechazados = rechazados;
        Motivo = motivo;
        FolioDetenido = folioDetenido;
        DescripcionMotivo = descripcion;
    }

    /// <summary>Asignaciones realizadas, en orden de prioridad (folio -&gt; placa). Copia.</summary>
    public AsignacionPedido[] Asignaciones => (AsignacionPedido[])_asignaciones.Clone();

    /// <summary>Pedidos rechazados por exceder la capacidad del vehiculo mas grande. Copia.</summary>
    public PedidoRechazado[] Rechazados => (PedidoRechazado[])_rechazados.Clone();

    /// <summary>Motivo por el que termino la corrida.</summary>
    public MotivoDetencion Motivo { get; }

    /// <summary>Folio del pedido que quedo esperando en el frente de la cola, o <c>null</c> si la cola quedo vacia.</summary>
    public long? FolioDetenido { get; }

    /// <summary>Explicacion legible del motivo.</summary>
    public string DescripcionMotivo { get; }
}
