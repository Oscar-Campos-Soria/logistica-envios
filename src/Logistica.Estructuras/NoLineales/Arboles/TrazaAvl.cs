using System.Globalization;
using Logistica.Estructuras.Lineales;

namespace Logistica.Estructuras.NoLineales.Arboles;

/// <summary>
/// Traza de insercion del <see cref="ArbolAvl{TClave, TValor}"/>: por cada clave, el camino recorrido, la rotacion que
/// provoco (tipo, nodo desbalanceado, factor y pivote) y la altura resultante. Pensada para la demostracion.
/// </summary>
/// <remarks>
/// La traza instala un <see cref="IRegistroRotaciones{TClave}"/> en el arbol solo mientras inserta y lo quita al
/// terminar (aunque falle). No es segura para hilos: no use el mismo arbol desde otro hilo mientras se traza.
/// Tiempo O(k log n) para k claves (el camino se reconstruye con una busqueda O(log n) antes de cada insercion);
/// espacio O(k log n) de los caminos.
/// </remarks>
public static class TrazaAvl
{
    /// <summary>Inserta las claves en un AVL nuevo (valor = clave) y devuelve la traza.</summary>
    /// <param name="claves">Claves distintas, en orden de insercion.</param>
    /// <returns>Un paso por clave.</returns>
    /// <exception cref="ArgumentNullException">Si <paramref name="claves"/> es <c>null</c>.</exception>
    /// <exception cref="Excepciones.ClaveDuplicadaException">Si una clave se repite.</exception>
    public static PasoTrazaAvl<TClave>[] Insertar<TClave>(TClave[] claves)
        where TClave : notnull
        => Insertar(new ArbolAvl<TClave, TClave>(), claves);

    /// <summary>Inserta las claves en <paramref name="arbol"/> (valor = clave) y devuelve la traza.</summary>
    /// <param name="arbol">Arbol donde se inserta (puede tener claves previas); queda con las claves nuevas.</param>
    /// <param name="claves">Claves distintas, en orden de insercion.</param>
    /// <returns>Un paso por clave.</returns>
    /// <exception cref="ArgumentNullException">Si algun argumento es <c>null</c>.</exception>
    /// <exception cref="Excepciones.ClaveDuplicadaException">Si una clave ya existe (las anteriores si quedaron insertadas).</exception>
    public static PasoTrazaAvl<TClave>[] Insertar<TClave>(ArbolAvl<TClave, TClave> arbol, TClave[] claves)
        where TClave : notnull
    {
        ArgumentNullException.ThrowIfNull(arbol);
        ArgumentNullException.ThrowIfNull(claves);
        var registro = new Registro<TClave>();
        var pasos = new PasoTrazaAvl<TClave>[claves.Length];
        arbol.RegistroRotaciones = registro;
        try
        {
            for (int i = 0; i < claves.Length; i++)
            {
                TClave[] camino = Camino(arbol, claves[i]);
                registro.Rotaciones.Limpiar();
                arbol.Agregar(claves[i], claves[i]);
                pasos[i] = new PasoTrazaAvl<TClave>(i + 1, claves[i], camino, registro.Rotaciones.ACopiaArreglo()) { AlturaDespues = arbol.Altura };
            }
        }
        finally
        {
            arbol.RegistroRotaciones = null;
        }

        return pasos;
    }

    /// <summary>Tabla de texto: paso | clave | camino | rotacion | pivote | altura.</summary>
    /// <remarks>Tiempo O(k log n), espacio O(k log n) del texto.</remarks>
    /// <param name="pasos">Traza.</param>
    /// <returns>La tabla.</returns>
    /// <exception cref="ArgumentNullException">Si <paramref name="pasos"/> es <c>null</c>.</exception>
    public static string FormatearTrazaAvl<TClave>(PasoTrazaAvl<TClave>[] pasos)
    {
        ArgumentNullException.ThrowIfNull(pasos);
        var filas = new string[pasos.Length][];
        for (int i = 0; i < pasos.Length; i++)
        {
            PasoTrazaAvl<TClave> paso = pasos[i];
            bool rota = paso.Rotaciones.Length > 0;
            RotacionAvl<TClave> r = rota ? paso.Rotaciones[0] : default;
            filas[i] = new[]
            {
                paso.NumeroPaso.ToString(CultureInfo.InvariantCulture),
                Texto(paso.Clave),
                paso.Camino.Length == 0 ? "(arbol vacio)" : string.Join(" -> ", paso.Camino),
                rota ? $"{r.Tipo} en {Texto(r.NodoDesbalanceado)} (fb {r.FactorBalance.ToString("+0;-0;0", CultureInfo.InvariantCulture)})" : "-",
                rota ? Texto(r.Pivote) : "-",
                paso.AlturaDespues.ToString(CultureInfo.InvariantCulture),
            };
        }

        return TablaTexto.Formatear(
            new[] { "Paso", "Clave", "Camino", "Rotacion", "Pivote", "Altura" },
            filas,
            new[] { true, false, false, false, false, true });
    }

    private static string Texto<T>(T valor) => Convert.ToString(valor, CultureInfo.InvariantCulture) ?? string.Empty;

    /// <summary>Claves que visita la busqueda de <paramref name="clave"/> desde la raiz. O(log n).</summary>
    private static TClave[] Camino<TClave>(ArbolAvl<TClave, TClave> arbol, TClave clave)
        where TClave : notnull
    {
        var camino = new ArregloDinamico<TClave>();
        for (NodoAvl<TClave, TClave>? nodo = arbol.Raiz; nodo is not null;)
        {
            camino.Agregar(nodo.Clave);
            int comparacion = arbol.Comparador.Compare(clave, nodo.Clave);
            nodo = comparacion < 0 ? nodo.Izquierdo : comparacion > 0 ? nodo.Derecho : null;
        }

        return camino.ACopiaArreglo();
    }

    private sealed class Registro<TClave> : IRegistroRotaciones<TClave>
    {
        public ArregloDinamico<RotacionAvl<TClave>> Rotaciones { get; } = new();

        public void Registrar(RotacionAvl<TClave> rotacion) => Rotaciones.Agregar(rotacion);
    }
}
