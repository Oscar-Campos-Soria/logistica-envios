using Logistica.Dominio.Entidades;
using Logistica.Estructuras.Ordenamiento;

namespace Logistica.Servicios.Lotes;

/// <summary>Comparadores de <see cref="Paquete"/> para ordenar lotes. Todos son ascendentes; para descendente use <see cref="ComparadorInverso{T}"/>.</summary>
/// <remarks>Cada comparacion es O(1) (O(L) en los de texto, con L = longitud de la cadena).</remarks>
public static class ComparadoresPaquete
{
    /// <summary>Por peso en kg (el mas ligero primero).</summary>
    public static IComparer<Paquete> PorPeso { get; } = Comparer<Paquete>.Create((a, b) => a.PesoKg.CompareTo(b.PesoKg));

    /// <summary>Por codigo postal de destino (orden ordinal).</summary>
    public static IComparer<Paquete> PorCodigoPostal { get; } = Comparer<Paquete>.Create((a, b) => string.CompareOrdinal(a.CodigoPostal, b.CodigoPostal));

    /// <summary>Por urgencia: Express (0) antes que Estandar (1).</summary>
    public static IComparer<Paquete> PorUrgencia { get; } = Comparer<Paquete>.Create((a, b) => ((int)a.Prioridad).CompareTo((int)b.Prioridad));

    /// <summary>Por numero de guia (orden ordinal).</summary>
    public static IComparer<Paquete> PorGuia { get; } = Comparer<Paquete>.Create((a, b) => string.CompareOrdinal(a.NumeroGuia, b.NumeroGuia));

    /// <summary>Por urgencia y, a igual urgencia, por peso (encadenados con <see cref="ComparadorCompuesto{T}"/>).</summary>
    public static IComparer<Paquete> PorUrgenciaLuegoPeso { get; } = new ComparadorCompuesto<Paquete>(PorUrgencia, PorPeso);
}
