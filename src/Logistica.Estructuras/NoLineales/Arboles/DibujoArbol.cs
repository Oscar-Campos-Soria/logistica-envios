using System.Globalization;
using System.Text;
using Logistica.Estructuras.Lineales;

namespace Logistica.Estructuras.NoLineales.Arboles;

/// <summary>
/// Dibujo de texto de un <see cref="ArbolAvl{TClave, TValor}"/> pequeno, con la clave y el factor de balance de cada
/// nodo, p. ej. <c>40(-1)</c>.
/// </summary>
/// <remarks>
/// <para><b>De arriba hacia abajo</b> cuando cabe en <see cref="AnchoMaximo"/> columnas: cada nodo ocupa la columna de su
/// posicion INORDEN (asi ningun nodo se encima con otro) y las ramas <c>/</c> y <c>\</c> van a la mitad entre padre e
/// hijo. <b>De lado</b> si no cabe: una linea por nodo, derecho arriba e izquierdo abajo, 4 espacios de sangria por nivel
/// (girando la cabeza a la izquierda se ve el arbol).</para>
/// <para>Tiempo O(n · h) (una linea de ancho O(n) por nivel), espacio O(n · h) del texto.</para>
/// </remarks>
public static class DibujoArbol
{
    /// <summary>Maximo de nodos que se dibujan.</summary>
    public const int MaximoNodos = 31;

    /// <summary>Ancho maximo, en columnas, del dibujo de arriba hacia abajo.</summary>
    public const int AnchoMaximo = 120;

    /// <summary>Dibuja el arbol.</summary>
    /// <param name="arbol">Arbol de a lo mas <see cref="MaximoNodos"/> nodos.</param>
    /// <returns>El dibujo, o <c>(arbol vacio)</c>.</returns>
    /// <exception cref="ArgumentNullException">Si el arbol es <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Si tiene mas de <see cref="MaximoNodos"/> nodos.</exception>
    public static string Dibujar<TClave, TValor>(ArbolAvl<TClave, TValor> arbol)
        where TClave : notnull
    {
        ArgumentNullException.ThrowIfNull(arbol);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(arbol.Contar, MaximoNodos, nameof(arbol));
        if (arbol.Raiz is null)
        {
            return "(arbol vacio)";
        }

        var nodos = new ArregloDinamico<Ubicacion>();
        Inorden(arbol.Raiz, 0, -1, nodos);
        int celda = 0;
        foreach (Ubicacion u in nodos)
        {
            celda = Math.Max(celda, u.Etiqueta.Length + 1);
        }

        return celda * nodos.Contar <= AnchoMaximo
            ? DeArribaHaciaAbajo(nodos, celda, arbol.Altura)
            : DeLado(arbol.Raiz, 0, new StringBuilder()).ToString().TrimEnd();
    }

    private static string Etiqueta<TClave, TValor>(NodoAvl<TClave, TValor> nodo) =>
        $"{Convert.ToString(nodo.Clave, CultureInfo.InvariantCulture)}({BalanceoAvl.FactorBalance(nodo).ToString(CultureInfo.InvariantCulture)})";

    /// <summary>Etiqueta, nivel y padre (indice inorden, -1 la raiz) de cada nodo, en orden inorden.</summary>
    private static void Inorden<TClave, TValor>(NodoAvl<TClave, TValor> nodo, int nivel, int padre, ArregloDinamico<Ubicacion> nodos)
    {
        // El indice propio se conoce hasta terminar el subarbol izquierdo: se reserva y se corrige el padre de los hijos.
        int primero = nodos.Contar;
        if (nodo.Izquierdo is not null)
        {
            Inorden(nodo.Izquierdo, nivel + 1, -2, nodos);
        }

        int propio = nodos.Contar;
        nodos.Agregar(new Ubicacion(Etiqueta(nodo), nivel, padre));
        CorregirPadres(nodos, primero, propio, propio);
        if (nodo.Derecho is not null)
        {
            int inicioDerecho = nodos.Contar;
            Inorden(nodo.Derecho, nivel + 1, -2, nodos);
            CorregirPadres(nodos, inicioDerecho, nodos.Contar, propio);
        }
    }

    /// <summary>El hijo directo (marcado con -2) dentro de [desde, hasta) recibe a <paramref name="padre"/>.</summary>
    private static void CorregirPadres(ArregloDinamico<Ubicacion> nodos, int desde, int hasta, int padre)
    {
        for (int i = desde; i < hasta; i++)
        {
            if (nodos[i].Padre == -2)
            {
                nodos[i] = nodos[i] with { Padre = padre };
            }
        }
    }

    private static string DeArribaHaciaAbajo(ArregloDinamico<Ubicacion> nodos, int celda, int altura)
    {
        int ancho = celda * nodos.Contar;
        var lineas = new char[(2 * altura) - 1][];
        for (int l = 0; l < lineas.Length; l++)
        {
            lineas[l] = new string(' ', ancho).ToCharArray();
        }

        for (int i = 0; i < nodos.Contar; i++)
        {
            Ubicacion u = nodos[i];
            int centro = (i * celda) + (celda / 2);
            u.Etiqueta.CopyTo(0, lineas[2 * u.Nivel], centro - (u.Etiqueta.Length / 2), u.Etiqueta.Length);
            if (u.Padre >= 0)
            {
                int centroPadre = (u.Padre * celda) + (celda / 2);
                lineas[(2 * u.Nivel) - 1][(centro + centroPadre) / 2] = i < u.Padre ? '/' : '\\';
            }
        }

        var texto = new StringBuilder();
        for (int l = 0; l < lineas.Length; l++)
        {
            texto.Append(l == 0 ? string.Empty : Environment.NewLine).Append(new string(lineas[l]).TrimEnd());
        }

        return texto.ToString();
    }

    private static StringBuilder DeLado<TClave, TValor>(NodoAvl<TClave, TValor>? nodo, int nivel, StringBuilder texto)
    {
        if (nodo is null)
        {
            return texto;
        }

        DeLado(nodo.Derecho, nivel + 1, texto);
        texto.Append(' ', 4 * nivel).Append(Etiqueta(nodo)).AppendLine();
        return DeLado(nodo.Izquierdo, nivel + 1, texto);
    }

    private readonly record struct Ubicacion(string Etiqueta, int Nivel, int Padre);
}
