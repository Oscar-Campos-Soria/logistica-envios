namespace Logistica.Estructuras.Ordenamiento;

/// <summary>
/// MergeSort (von Neumann, 1945) descendente (top-down) y ESTABLE: divide el rango a la mitad, ordena cada
/// mitad recursivamente y las MEZCLA. Se usa cuando importa conservar un orden previo entre iguales, p. ej.
/// ordenar por codigo postal conservando, dentro de cada codigo, el orden previo por urgencia.
/// </summary>
/// <remarks>
/// <para><b>Mejoras.</b> (1) Un solo arreglo auxiliar de n posiciones reservado UNA vez y reutilizado por todas
/// las mezclas (no un arreglo nuevo por llamada). (2) Corte a <see cref="InsercionSort"/> (estable) en
/// subarreglos de <see cref="UmbralInsercion"/> o menos. (3) Si <c>datos[medio - 1] &lt;= datos[medio]</c> las dos
/// mitades ya estan en orden y se omite la mezcla: con datos ya ordenados el costo baja a O(n).</para>
/// <para><b>Estabilidad.</b> Al mezclar, ante un empate se toma primero el elemento de la mitad IZQUIERDA (que
/// estaba antes en el arreglo original), asi que los iguales conservan su orden relativo.</para>
/// <para><b>Complejidad.</b> Tiempo O(n log n) en el mejor, promedio y peor caso (la division siempre es por la
/// mitad: log2(n) niveles con O(n) de trabajo cada uno); con datos ya ordenados, O(n) gracias a la mejora (3).
/// Espacio O(n) del auxiliar + O(log n) de pila de llamadas. Estable.</para>
/// </remarks>
public static class MergeSort
{
    /// <summary>Tamano de subarreglo a partir del cual se usa <see cref="InsercionSort"/>.</summary>
    public const int UmbralInsercion = 16;

    /// <summary>Ordena ascendentemente <c>datos[0..contar)</c> en su lugar, de forma estable.</summary>
    /// <remarks>Tiempo O(n log n) en todos los casos; espacio O(n); estable.</remarks>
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
        new Mezclador<T>(datos, new T[contar], orden).OrdenarRango(0, contar); // el auxiliar se reserva una sola vez: O(n)
    }

    /// <summary>Datos, arreglo auxiliar y comparador de una llamada a <see cref="Ordenar{T}"/>.</summary>
    private sealed class Mezclador<T>
    {
        private readonly T[] _datos;
        private readonly T[] _auxiliar;
        private readonly IComparer<T> _comparador;

        public Mezclador(T[] datos, T[] auxiliar, IComparer<T> comparador)
        {
            _datos = datos;
            _auxiliar = auxiliar;
            _comparador = comparador;
        }

        /// <summary>Ordena el rango semiabierto [inicio, fin).</summary>
        public void OrdenarRango(int inicio, int fin)
        {
            int n = fin - inicio;
            if (n <= UmbralInsercion)
            {
                InsercionSort.OrdenarSinValidar(_datos, inicio, fin - 1, _comparador);
                return;
            }

            int medio = inicio + (n / 2);
            OrdenarRango(inicio, medio);
            OrdenarRango(medio, fin);

            if (_comparador.Compare(_datos[medio - 1], _datos[medio]) <= 0)
            {
                return; // las mitades ya estan en orden: no hace falta mezclar
            }

            Mezclar(inicio, medio, fin);
        }

        /// <summary>Mezcla las mitades ordenadas [inicio, medio) y [medio, fin). O(n) tiempo.</summary>
        private void Mezclar(int inicio, int medio, int fin)
        {
            for (int k = inicio; k < fin; k++)
            {
                _auxiliar[k] = _datos[k];
            }

            int izquierda = inicio;
            int derecha = medio;
            int destino = inicio;
            while (izquierda < medio && derecha < fin)
            {
                // Solo se toma de la derecha si es ESTRICTAMENTE menor: en empate gana la izquierda (estabilidad).
                _datos[destino++] = _comparador.Compare(_auxiliar[derecha], _auxiliar[izquierda]) < 0
                    ? _auxiliar[derecha++]
                    : _auxiliar[izquierda++];
            }

            while (izquierda < medio)
            {
                _datos[destino++] = _auxiliar[izquierda++];
            }

            // Si sobraron elementos de la derecha ya estan en su posicion final (destino == derecha).
        }
    }
}
