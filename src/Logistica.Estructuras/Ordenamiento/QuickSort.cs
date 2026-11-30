namespace Logistica.Estructuras.Ordenamiento;

/// <summary>
/// QuickSort (Hoare, 1961) con tres mejoras: pivote por MEDIANA DE TRES, particion de TRES VIAS
/// (problema de la bandera holandesa: <c>&lt; pivote | == pivote | &gt; pivote</c>) y corte a
/// <see cref="InsercionSort"/> en subarreglos pequenos. Es el algoritmo de ordenamiento PRINCIPAL del proyecto
/// (p. ej. ordenar pedidos por urgencia, peso o destino).
/// </summary>
/// <remarks>
/// <para><b>Funcionamiento.</b> Se elige un pivote, se reacomoda el subarreglo en tres zonas
/// <c>[ &lt; pivote | == pivote | &gt; pivote ]</c> y se ordenan recursivamente solo las zonas &lt; y &gt;;
/// la zona == ya esta en su lugar definitivo.</para>
/// <para><b>Mediana de tres.</b> El pivote es la mediana de <c>datos[inicio]</c>, <c>datos[medio]</c> y
/// <c>datos[fin]</c>. Con datos ya ordenados o en orden inverso (muy comunes: guias consecutivas) elige el
/// valor central y la particion queda balanceada; con "primer elemento como pivote" esas entradas serian el
/// peor caso O(n^2).</para>
/// <para><b>Tres vias.</b> Al ordenar por urgencia solo hay 2 o 3 valores distintos. Una particion de 2 vias
/// deja los iguales al pivote dentro de las zonas a ordenar y, con muchos repetidos, degenera a O(n^2). Con
/// 3 vias todos los iguales salen de una vez: con k valores distintos el costo es O(n log k).</para>
/// <para><b>Esquema de particion: Bentley-McIlroy</b> ("Engineering a Sort Function", 1993). Recorre desde
/// AMBOS extremos como la particion de Hoare; los iguales al pivote que encuentra se apartan a las orillas y
/// al final se mueven al centro. Se eligio en lugar del recorrido de un solo sentido de Dijkstra porque este
/// ultimo manda los mayores al final intercambiandolos uno por uno, lo que deja la zona derecha con forma de
/// "organo" (sube y cae al minimo al final); en esa forma la mediana de tres elige un pivote casi minimo y,
/// MEDIDO en las pruebas, con 100,000 datos ya ordenados costaba 10.2 n log2 n comparaciones en vez de 0.85.
/// Bentley-McIlroy conserva ordenadas las zonas de una entrada ya ordenada.</para>
/// <para><b>Pila de llamadas O(log n) garantizada.</b> Tras particionar, se RECURRE solo sobre la zona mas
/// pequena y se ITERA (bucle) sobre la mas grande. Cada llamada recursiva recibe a lo mas la mitad del rango,
/// asi que la profundidad nunca supera log2(n), incluso en el peor caso de comparaciones.</para>
/// <para><b>Complejidad.</b> Tiempo: mejor y promedio O(n log n); PEOR O(n^2). Con mediana de tres el peor caso
/// requiere una entrada ADVERSARIA construida a proposito (p. ej. las secuencias "median-of-3 killer" de
/// Musser, o el comparador adversario de McIlroy) para que la mediana de tres caiga siempre junto a un extremo
/// y cada particion separe solo O(1) elementos; no ocurre con datos ordenados, inversos, repetidos ni
/// aleatorios. El patron "organo" (sube y baja) es un caso desfavorable conocido de la mediana de tres: no es
/// cuadratico, pero cuesta varias veces n log2 n (3.6 con n = 100,000); una mediana de nueve ("ninther") lo
/// corregiria. Espacio O(log n) (solo la pila de llamadas; es in-place). NO es ESTABLE: los intercambios de la
/// particion pueden invertir el orden relativo de elementos iguales (para eso esta <see cref="MergeSort"/>).</para>
/// </remarks>
public static class QuickSort
{
    /// <summary>
    /// Tamano de subarreglo a partir del cual se usa <see cref="InsercionSort"/>: para n &lt;= 16 la insercion
    /// (O(n^2) pero sin recursion ni intercambios de particion) es mas rapida que seguir particionando.
    /// </summary>
    public const int UmbralInsercion = 16;

    [ThreadStatic]
    private static int _profundidadMaxima;

    /// <summary>
    /// Profundidad maxima de recursion alcanzada por la ultima llamada a <see cref="Ordenar{T}"/> en este hilo
    /// (diagnostico para las pruebas de la garantia O(log n)).
    /// </summary>
    internal static int ProfundidadMaximaUltimaLlamada => _profundidadMaxima;

    /// <summary>Ordena ascendentemente <c>datos[0..contar)</c> en su lugar.</summary>
    /// <remarks>Tiempo O(n log n) mejor y promedio, O(n^2) peor; espacio O(log n); no estable.</remarks>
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
        _profundidadMaxima = 0;
        if (contar < 2)
        {
            return;
        }

        new Ordenador<T>(datos, comparador ?? OrdenamientoComun.ComparadorPorDefecto<T>()).OrdenarRango(0, contar - 1, 1);
    }

    /// <summary>
    /// Ordenamiento de un arreglo concreto: guarda <c>datos</c> y <c>comparador</c> para que no viajen como parametros en
    /// cada llamada recursiva. Una instancia por llamada a <see cref="Ordenar{T}"/>.
    /// </summary>
    private sealed class Ordenador<T>
    {
        private readonly T[] _datos;
        private readonly IComparer<T> _comparador;

        public Ordenador(T[] datos, IComparer<T> comparador)
        {
            _datos = datos;
            _comparador = comparador;
        }

        /// <summary>Ordena el rango cerrado [inicio, fin]: recursion sobre la zona menor, bucle sobre la mayor.</summary>
        public void OrdenarRango(int inicio, int fin, int profundidad)
        {
            if (profundidad > _profundidadMaxima)
            {
                _profundidadMaxima = profundidad;
            }

            while (fin - inicio + 1 > UmbralInsercion)
            {
                MedianaDeTresAlInicio(inicio, fin);
                (int finMenores, int inicioMayores) = Particionar3Vias(inicio, fin);

                // Zonas pendientes: [inicio, finMenores] y [inicioMayores, fin]. La de en medio ya esta en su lugar.
                if (finMenores - inicio < fin - inicioMayores)
                {
                    OrdenarRango(inicio, finMenores, profundidad + 1);
                    inicio = inicioMayores;
                }
                else
                {
                    OrdenarRango(inicioMayores, fin, profundidad + 1);
                    fin = finMenores;
                }
            }

            InsercionSort.OrdenarSinValidar(_datos, inicio, fin, _comparador);
        }

        /// <summary>
        /// Ordena entre si <c>datos[inicio]</c>, <c>datos[medio]</c> y <c>datos[fin]</c> (3 comparaciones como maximo)
        /// y mueve la mediana de los tres a <c>datos[inicio]</c>, donde la espera la particion. Ademas
        /// <c>datos[fin]</c> queda &gt;= pivote, lo que sirve de centinela al recorrido de izquierda a derecha.
        /// </summary>
        private void MedianaDeTresAlInicio(int inicio, int fin)
        {
            int medio = inicio + ((fin - inicio) / 2);
            IntercambiarSiMenor(medio, inicio);
            IntercambiarSiMenor(fin, inicio);
            IntercambiarSiMenor(fin, medio);
            OrdenamientoComun.Intercambiar(_datos, inicio, medio);
        }

        private void IntercambiarSiMenor(int a, int b)
        {
            if (_comparador.Compare(_datos[a], _datos[b]) < 0)
            {
                OrdenamientoComun.Intercambiar(_datos, a, b);
            }
        }

        /// <summary>
        /// Particion de tres vias de Bentley-McIlroy con pivote en <c>datos[inicio]</c>. Al terminar:
        /// <c>[inicio, FinMenores]</c> &lt; pivote, <c>(FinMenores, InicioMayores)</c> == pivote y
        /// <c>[InicioMayores, fin]</c> &gt; pivote. Tiempo O(n), espacio O(1).
        /// </summary>
        /// <remarks>
        /// Invariante durante el recorrido:
        /// <c>[inicio, p] == | (p, i) &lt; | [i, j] sin revisar | (j, q) &gt; | [q, fin] ==</c>.
        /// i avanza mientras encuentra menores, j retrocede mientras encuentra mayores; al detenerse ambos se
        /// intercambian, y si alguno quedo igual al pivote se aparta a su orilla (p o q). Al cruzarse, los iguales
        /// de las dos orillas se mueven al centro.
        /// </remarks>
        private (int FinMenores, int InicioMayores) Particionar3Vias(int inicio, int fin)
        {
            T pivote = _datos[inicio];
            var cursores = new Cursores { I = inicio, J = fin + 1, P = inicio, Q = fin + 1 };
            while (BarrerHastaCruzarse(ref cursores, inicio, fin, pivote))
            {
            }

            return MoverIgualesAlCentro(cursores, inicio, fin);
        }

        /// <summary>Un paso del barrido desde ambos extremos. Devuelve <c>false</c> cuando i y j se cruzaron.</summary>
        private bool BarrerHastaCruzarse(ref Cursores c, int inicio, int fin, T pivote)
        {
            while (_comparador.Compare(_datos[++c.I], pivote) < 0)
            {
                if (c.I == fin)
                {
                    break;
                }
            }

            while (_comparador.Compare(pivote, _datos[--c.J]) < 0)
            {
                if (c.J == inicio)
                {
                    break;
                }
            }

            if (c.I == c.J && _comparador.Compare(_datos[c.I], pivote) == 0)
            {
                OrdenamientoComun.Intercambiar(_datos, ++c.P, c.I);
            }

            if (c.I >= c.J)
            {
                return false;
            }

            OrdenamientoComun.Intercambiar(_datos, c.I, c.J);
            ApartarIguales(ref c, pivote);
            return true;
        }

        /// <summary>Tras intercambiar i y j: si alguno quedo igual al pivote, se aparta a su orilla (p o q). O(1).</summary>
        private void ApartarIguales(ref Cursores c, T pivote)
        {
            if (_comparador.Compare(_datos[c.I], pivote) == 0)
            {
                OrdenamientoComun.Intercambiar(_datos, ++c.P, c.I);
            }

            if (_comparador.Compare(_datos[c.J], pivote) == 0)
            {
                OrdenamientoComun.Intercambiar(_datos, --c.Q, c.J);
            }
        }

        /// <summary>Lleva los iguales apartados en las orillas [inicio, p] y [q, fin] al centro.</summary>
        private (int FinMenores, int InicioMayores) MoverIgualesAlCentro(Cursores c, int inicio, int fin)
        {
            int j = c.J;
            int i = j + 1;
            for (int k = inicio; k <= c.P; k++)
            {
                OrdenamientoComun.Intercambiar(_datos, k, j--);
            }

            for (int k = fin; k >= c.Q; k--)
            {
                OrdenamientoComun.Intercambiar(_datos, k, i++);
            }

            return (j, i);
        }
    }

    /// <summary>Indices del barrido de la particion de tres vias.</summary>
    private struct Cursores
    {
        public int I;
        public int J;
        public int P;
        public int Q;
    }
}
