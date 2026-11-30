namespace Logistica.Servicios.Lotes;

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
