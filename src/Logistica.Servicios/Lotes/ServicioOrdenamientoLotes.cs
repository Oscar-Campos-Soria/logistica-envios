using Logistica.Dominio.Entidades;
using Logistica.Estructuras.Ordenamiento;

namespace Logistica.Servicios.Lotes;

/// <summary>Criterio de orden de un lote de paquetes.</summary>
public enum CriterioOrden
{
    /// <summary>Por peso.</summary>
    Peso = 0,

    /// <summary>Por codigo postal de destino.</summary>
    CodigoPostal = 1,

    /// <summary>Por urgencia (Express primero).</summary>
    Urgencia = 2,

    /// <summary>Por urgencia y luego por peso.</summary>
    UrgenciaLuegoPeso = 3,

    /// <summary>Por numero de guia.</summary>
    NumeroGuia = 4,
}

/// <summary>Algoritmo de ordenamiento a usar.</summary>
public enum AlgoritmoOrden
{
    /// <summary>QuickSort de 3 vias (no estable, el mas rapido en promedio).</summary>
    QuickSort = 0,

    /// <summary>MergeSort (estable).</summary>
    MergeSort = 1,

    /// <summary>HeapSort (O(n log n) garantizado, O(1) de espacio, no estable).</summary>
    HeapSort = 2,
}

/// <summary>Ordena lotes de paquetes con los algoritmos propios de <c>Logistica.Estructuras.Ordenamiento</c>.</summary>
/// <remarks>Nunca modifica el arreglo recibido: ordena una copia (espacio O(n) adicional).</remarks>
public static class ServicioOrdenamientoLotes
{
    /// <summary>Devuelve una copia del lote ordenada por un criterio.</summary>
    /// <remarks>
    /// Tiempo O(n log n) (QuickSort: O(n^2) solo con entradas adversarias); espacio O(n) de la copia + el del algoritmo
    /// (QuickSort O(log n), MergeSort O(n), HeapSort O(1)).
    /// </remarks>
    /// <param name="lote">Paquetes a ordenar (no se modifica).</param>
    /// <param name="criterio">Criterio de orden.</param>
    /// <param name="algoritmo">Algoritmo; por defecto QuickSort.</param>
    /// <param name="descendente">Si es <c>true</c>, invierte el orden.</param>
    /// <returns>Arreglo nuevo ordenado.</returns>
    /// <exception cref="ArgumentNullException">Si el lote o algun paquete es <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Si el criterio o el algoritmo no estan definidos.</exception>
    public static Paquete[] Ordenar(Paquete[] lote, CriterioOrden criterio, AlgoritmoOrden algoritmo = AlgoritmoOrden.QuickSort, bool descendente = false)
    {
        Paquete[] copia = CopiarValidando(lote);
        IComparer<Paquete> comparador = ComparadorPara(criterio);
        if (descendente)
        {
            comparador = new ComparadorInverso<Paquete>(comparador);
        }

        switch (algoritmo)
        {
            case AlgoritmoOrden.QuickSort:
                QuickSort.Ordenar(copia, copia.Length, comparador);
                break;
            case AlgoritmoOrden.MergeSort:
                MergeSort.Ordenar(copia, copia.Length, comparador);
                break;
            case AlgoritmoOrden.HeapSort:
                HeapSort.Ordenar(copia, copia.Length, comparador);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(algoritmo), algoritmo, "Algoritmo de ordenamiento no definido.");
        }

        return copia;
    }

    /// <summary>
    /// Orden ESTABLE por varios criterios: <paramref name="criterios"/>[0] es el mas significativo. Aplica una pasada de
    /// <see cref="MergeSort"/> por criterio, del MENOS significativo (el ultimo) al MAS significativo (el primero).
    /// </summary>
    /// <remarks>
    /// <para><b>Por que funciona</b> (mismo principio que el radix sort LSD): la ultima pasada ordena por el criterio
    /// principal; como MergeSort es ESTABLE, los paquetes que empatan en el criterio principal conservan el orden que les
    /// dejo la pasada anterior, que fue por el segundo criterio, y asi sucesivamente. El resultado es el orden
    /// lexicografico (criterio 0, luego 1, luego 2...). Con un algoritmo no estable (QuickSort, HeapSort) cada pasada
    /// destruiria el orden de la anterior.</para>
    /// <para>Tiempo O(c · n log n), con c = numero de criterios; espacio O(n).</para>
    /// </remarks>
    /// <param name="lote">Paquetes a ordenar (no se modifica).</param>
    /// <param name="criterios">Criterios del mas al menos significativo; al menos uno.</param>
    /// <returns>Arreglo nuevo ordenado.</returns>
    /// <exception cref="ArgumentNullException">Si el lote, algun paquete o los criterios son <c>null</c>.</exception>
    /// <exception cref="ArgumentException">Si no se da ningun criterio.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Si algun criterio no esta definido.</exception>
    public static Paquete[] OrdenarEstable(Paquete[] lote, params CriterioOrden[] criterios)
    {
        ArgumentNullException.ThrowIfNull(criterios);
        if (criterios.Length == 0)
        {
            throw new ArgumentException("Se necesita al menos un criterio de orden.", nameof(criterios));
        }

        Paquete[] copia = CopiarValidando(lote);
        for (int i = criterios.Length - 1; i >= 0; i--)
        {
            MergeSort.Ordenar(copia, copia.Length, ComparadorPara(criterios[i]));
        }

        return copia;
    }

    /// <summary>Comparador ascendente que corresponde a un criterio.</summary>
    /// <param name="criterio">Criterio de orden.</param>
    /// <returns>El comparador.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Si el criterio no esta definido.</exception>
    public static IComparer<Paquete> ComparadorPara(CriterioOrden criterio) => criterio switch
    {
        CriterioOrden.Peso => ComparadoresPaquete.PorPeso,
        CriterioOrden.CodigoPostal => ComparadoresPaquete.PorCodigoPostal,
        CriterioOrden.Urgencia => ComparadoresPaquete.PorUrgencia,
        CriterioOrden.UrgenciaLuegoPeso => ComparadoresPaquete.PorUrgenciaLuegoPeso,
        CriterioOrden.NumeroGuia => ComparadoresPaquete.PorGuia,
        _ => throw new ArgumentOutOfRangeException(nameof(criterio), criterio, "Criterio de orden no definido."),
    };

    private static Paquete[] CopiarValidando(Paquete[] lote)
    {
        ArgumentNullException.ThrowIfNull(lote);
        var copia = new Paquete[lote.Length];
        for (int i = 0; i < lote.Length; i++)
        {
            copia[i] = lote[i] ?? throw new ArgumentNullException(nameof(lote), $"El paquete {i} del lote es null.");
        }

        return copia;
    }
}
