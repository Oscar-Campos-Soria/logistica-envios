namespace Logistica.Web.Dtos;

/// <summary>Respuesta de GET /api/guias/{guia}: resultado y tiempos de la tabla hash contra la busqueda secuencial.</summary>
/// <param name="Guia">Guia buscada.</param>
/// <param name="Encontrada">Si existe en el catalogo.</param>
/// <param name="Paquete">Paquete (null si no existe).</param>
/// <param name="Pedido">Pedido al que pertenece (null si no existe).</param>
/// <param name="MicrosegundosHash">Tiempo de la tabla hash.</param>
/// <param name="MicrosegundosSecuencial">Tiempo de la busqueda secuencial (null si no existe: no se mide).</param>
/// <param name="PaquetesEnCatalogo">Paquetes registrados (n de la busqueda secuencial).</param>
public sealed record BusquedaGuiaDto(string Guia, bool Encontrada, PaqueteDto? Paquete, PedidoDto? Pedido, double MicrosegundosHash, double? MicrosegundosSecuencial, int PaquetesEnCatalogo);
