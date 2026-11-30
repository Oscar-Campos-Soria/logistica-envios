namespace Logistica.Estructuras.Ordenamiento;

/// <summary>
/// HeapSort (Williams, 1964; construccion de Floyd, 1964) IN-PLACE: convierte el propio arreglo en un
/// MONTICULO MAXIMO y repetidamente mueve la raiz (el maximo) al final del rango sin ordenar.
/// </summary>
/// <remarks>
/// <para><b>Fases.</b> (1) Heapify de Floyd: se hunde cada nodo interno desde el ultimo padre hasta la raiz;
/// cuesta O(n) porque la mayoria de los nodos estan cerca de las hojas. (2) n - 1 extracciones: se intercambia
/// la raiz con la ultima posicion del monticulo, el monticulo se reduce en 1 y se hunde la nueva raiz (O(log n)).</para>
/// <para>Hijos de la posicion i: 2i + 1 y 2i + 2. Implementacion propia sobre el arreglo: no se reutiliza
/// <c>ColaPrioridad</c> porque esta reserva su propio arreglo y aqui el ordenamiento debe ser in-place.</para>
/// <para><b>Complejidad.</b> Tiempo O(n log n) GARANTIZADO en mejor, promedio y peor caso (no tiene entradas
/// patologicas como QuickSort). Espacio O(1): ni arreglo auxiliar ni recursion. NO es estable: el intercambio
/// de la raiz con el final puede saltar sobre elementos iguales. En la practica es mas lento que QuickSort por
/// su mal uso de la cache (los saltos 2i + 1 recorren el arreglo de forma dispersa).</para>
/// </remarks>
public static class HeapSort
{
    /// <summary>Ordena ascendentemente <c>datos[0..contar)</c> en su lugar.</summary>
    /// <remarks>Tiempo O(n log n) en todos los casos; espacio O(1); no estable.</remarks>
    /// <typeparam name="T">Tipo de los elementos.</typeparam>
    /// <param name="datos">Arreglo a ordenar; las posiciones desde <paramref name="contar"/> no se tocan.</param>
    /// <param name="contar">Cuantas posiciones, desde 0, se ordenan.</param>
    /// <param name="comparador">
    /// Orden a aplicar; si es <c>null</c>: <see cref="StringComparer.Ordinal"/> para <c>string</c> y
    /// <see cref="Comparer{T}.Default"/> para los demas tipos.
    /// </param>
    /// <exception cref="ArgumentNullException">Si <paramref name="datos"/> es <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Si <paramref name="contar"/> no esta en [0, datos.Length].</exception>
    public static void Ordenar<T>(T[] datos, int contar, IComparer<T>? comparador = null)
    {
        OrdenamientoComun.Validar(datos, contar);
        if (contar < 2)
        {
            return;
        }

        IComparer<T> orden = comparador ?? OrdenamientoComun.ComparadorPorDefecto<T>();

        // Fase 1: heapify de Floyd, O(n).
        for (int i = (contar / 2) - 1; i >= 0; i--)
        {
            Hundir(datos, i, contar, orden);
        }

        // Fase 2: extraer el maximo n - 1 veces, O(n log n).
        for (int fin = contar - 1; fin > 0; fin--)
        {
            OrdenamientoComun.Intercambiar(datos, 0, fin);
            Hundir(datos, 0, fin, orden);
        }
    }

    /// <summary>Hunde <c>datos[indice]</c> dentro del monticulo maximo <c>datos[0..tamano)</c>. Iterativo, O(log n).</summary>
    private static void Hundir<T>(T[] datos, int indice, int tamano, IComparer<T> comparador)
    {
        T elemento = datos[indice];
        while (true)
        {
            int hijo = (2 * indice) + 1;
            if (hijo >= tamano)
            {
                break;
            }

            if (hijo + 1 < tamano && comparador.Compare(datos[hijo + 1], datos[hijo]) > 0)
            {
                hijo++; // el mayor de los dos hijos
            }

            if (comparador.Compare(datos[hijo], elemento) <= 0)
            {
                break;
            }

            datos[indice] = datos[hijo];
            indice = hijo;
        }

        datos[indice] = elemento;
    }
}
