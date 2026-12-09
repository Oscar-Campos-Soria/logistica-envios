using Logistica.Dominio.Enumeraciones;

namespace Logistica.Servicios.Despacho;

/// <summary>Paquete pedido en un alta manual: su guia la asigna el sistema con el consecutivo del generador.</summary>
/// <param name="PesoKg">Peso en kg (de 0.1 a 1000).</param>
/// <param name="Prioridad">Prioridad de entrega.</param>
public readonly record struct PaqueteSolicitado(double PesoKg, Prioridad Prioridad);
