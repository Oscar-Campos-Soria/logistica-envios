using Logistica.Estructuras.Ordenamiento;

namespace Logistica.Benchmark.Infraestructura;

/// <summary>Estadisticas descriptivas de una serie de mediciones.</summary>
public static class Estadistica
{
    /// <summary>
    /// Mediana: el valor central de la serie ordenada; con un numero PAR de datos, el promedio de los dos centrales.
    /// Se prefiere a la media porque una repeticion interrumpida por el sistema operativo no la mueve.
    /// </summary>
    /// <param name="valores">Serie (no se modifica).</param>
    /// <returns>La mediana.</returns>
    /// <exception cref="ArgumentException">Si la serie esta vacia.</exception>
    public static double Mediana(double[] valores)
    {
        double[] ordenados = Ordenados(valores);
        int mitad = ordenados.Length / 2;
        return ordenados.Length % 2 == 1 ? ordenados[mitad] : (ordenados[mitad - 1] + ordenados[mitad]) / 2;
    }

    /// <summary>Minimo.</summary>
    /// <param name="valores">Serie.</param>
    /// <returns>El minimo.</returns>
    public static double Minimo(double[] valores) => Ordenados(valores)[0];

    /// <summary>Maximo.</summary>
    /// <param name="valores">Serie.</param>
    /// <returns>El maximo.</returns>
    public static double Maximo(double[] valores) => Ordenados(valores)[^1];

    /// <summary>Media aritmetica.</summary>
    /// <param name="valores">Serie.</param>
    /// <returns>La media.</returns>
    public static double Media(double[] valores)
    {
        Validar(valores);
        double suma = 0;
        foreach (double v in valores)
        {
            suma += v;
        }

        return suma / valores.Length;
    }

    /// <summary>
    /// Desviacion estandar MUESTRAL (divide entre n - 1, correccion de Bessel), porque las repeticiones son una muestra
    /// de todas las ejecuciones posibles. Con un solo dato es 0.
    /// </summary>
    /// <param name="valores">Serie.</param>
    /// <returns>La desviacion estandar.</returns>
    public static double DesviacionEstandar(double[] valores)
    {
        Validar(valores);
        if (valores.Length < 2)
        {
            return 0;
        }

        double media = Media(valores);
        double suma = 0;
        foreach (double v in valores)
        {
            suma += (v - media) * (v - media);
        }

        return Math.Sqrt(suma / (valores.Length - 1));
    }

    private static double[] Ordenados(double[] valores)
    {
        Validar(valores);
        var copia = (double[])valores.Clone();
        MergeSort.Ordenar(copia, copia.Length); // las propias estructuras del proyecto
        return copia;
    }

    private static void Validar(double[] valores)
    {
        ArgumentNullException.ThrowIfNull(valores);
        if (valores.Length == 0)
        {
            throw new ArgumentException("La serie esta vacia.", nameof(valores));
        }
    }
}
