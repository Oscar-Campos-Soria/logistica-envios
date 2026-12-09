namespace Logistica.Web.Dtos;

/// <summary>Detalle de un pedido para el panel lateral.</summary>
/// <param name="Pedido">Datos generales y estado actual.</param>
/// <param name="ClienteId">Id del cliente con que se registro.</param>
/// <param name="Destino">Codigo del nodo de destino.</param>
/// <param name="NombreDestino">Nombre del nodo de destino.</param>
/// <param name="Paquetes">Paquetes con sus guias.</param>
/// <param name="Historial">Registros de la bitacora que lo mencionan, en orden cronologico.</param>
public sealed record PedidoDetalleDto(PedidoDto Pedido, int ClienteId, string Destino, string NombreDestino, PaqueteDto[] Paquetes, RegistroBitacoraDto[] Historial);
