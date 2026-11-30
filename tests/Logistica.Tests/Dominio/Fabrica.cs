using Logistica.Dominio.Entidades;
using Logistica.Dominio.Enumeraciones;

namespace Logistica.Tests.Dominio;

/// <summary>Datos de prueba validos y deterministas.</summary>
public static class Fabrica
{
    public static readonly DateTime FechaBase = new(2026, 11, 30, 8, 0, 0, DateTimeKind.Local);

    public static Cliente Cliente(int id = 1) => new(id, $"Cliente {id}", "25700", $"DOM-{id:D4}");

    public static Paquete Paquete(int numero, double pesoKg = 5, Prioridad prioridad = Prioridad.Estandar, int clienteId = 1) =>
        new($"GUIA-{numero:D6}", pesoKg, "25700", prioridad, clienteId);

    /// <summary>Pedido de un paquete. Por defecto la fecha avanza un minuto por folio (orden de llegada = orden de folio).</summary>
    public static Pedido Pedido(long folio, Prioridad prioridad = Prioridad.Estandar, double pesoKg = 5, DateTime? fecha = null) =>
        new(folio, Cliente(), new[] { Paquete((int)folio, pesoKg, prioridad) }, fecha ?? FechaBase.AddMinutes(folio));
}
