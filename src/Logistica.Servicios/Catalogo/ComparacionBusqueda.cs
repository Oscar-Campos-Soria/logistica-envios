using Logistica.Dominio.Entidades;

namespace Logistica.Servicios.Catalogo;

/// <summary>Resultado de buscar una guia con la tabla hash y con busqueda secuencial (una medicion orientativa).</summary>
/// <param name="Guia">Guia buscada.</param>
/// <param name="Paquete">Paquete encontrado; <c>null</c> si la guia no existe.</param>
/// <param name="MicrosegundosHash">Tiempo de la busqueda en la tabla hash.</param>
/// <param name="MicrosegundosSecuencial">Tiempo de la busqueda secuencial; <c>null</c> si la guia no existe (no se mide).</param>
public sealed record ComparacionBusqueda(string Guia, Paquete? Paquete, double MicrosegundosHash, double? MicrosegundosSecuencial);
