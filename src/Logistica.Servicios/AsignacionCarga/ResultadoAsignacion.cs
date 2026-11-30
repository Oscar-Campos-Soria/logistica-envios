namespace Logistica.Servicios.AsignacionCarga;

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
