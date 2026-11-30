using Logistica.Estructuras.Lineales;

namespace Logistica.Estructuras.NoLineales.Arboles;

/// <summary>
/// Recorridos recursivos sobre los nodos de un <see cref="ArbolAvl{TClave, TValor}"/>: inorden, preorden, postorden y
/// rango con poda. Cada uno escribe en un destino ya dimensionado por el arbol.
/// </summary>
/// <remarks>Recorridos completos O(n) tiempo y O(log n) de recursion (la altura del AVL).</remarks>
internal static class RecorridosAvl
{
    /// <summary>Claves en orden IZQUIERDO - RAIZ - DERECHO en un arreglo nuevo de tamano <paramref name="contar"/>. O(n).</summary>
    public static TClave[] Inorden<TClave, TValor>(NodoAvl<TClave, TValor>? raiz, int contar)
    {
        var claves = new TClave[contar];
        int i = 0;
        Inorden(raiz, claves, ref i);
        return claves;
    }

    /// <summary>Valores en el orden inorden de sus claves en un arreglo nuevo. O(n).</summary>
    public static TValor[] InordenValores<TClave, TValor>(NodoAvl<TClave, TValor>? raiz, int contar)
    {
        var valores = new TValor[contar];
        int i = 0;
        InordenValores(raiz, valores, ref i);
        return valores;
    }

    /// <summary>Claves en orden RAIZ - IZQUIERDO - DERECHO en un arreglo nuevo. O(n).</summary>
    public static TClave[] Preorden<TClave, TValor>(NodoAvl<TClave, TValor>? raiz, int contar)
    {
        var claves = new TClave[contar];
        int i = 0;
        Preorden(raiz, claves, ref i);
        return claves;
    }

    /// <summary>Claves en orden IZQUIERDO - DERECHO - RAIZ en un arreglo nuevo. O(n).</summary>
    public static TClave[] Postorden<TClave, TValor>(NodoAvl<TClave, TValor>? raiz, int contar)
    {
        var claves = new TClave[contar];
        int i = 0;
        Postorden(raiz, claves, ref i);
        return claves;
    }

    /// <summary>Claves en orden IZQUIERDO - RAIZ - DERECHO. O(n).</summary>
    private static void Inorden<TClave, TValor>(NodoAvl<TClave, TValor>? nodo, TClave[] destino, ref int i)
    {
        if (nodo is null)
        {
            return;
        }

        Inorden(nodo.Izquierdo, destino, ref i);
        destino[i++] = nodo.Clave;
        Inorden(nodo.Derecho, destino, ref i);
    }

    /// <summary>Valores en el orden inorden de sus claves. O(n).</summary>
    private static void InordenValores<TClave, TValor>(NodoAvl<TClave, TValor>? nodo, TValor[] destino, ref int i)
    {
        if (nodo is null)
        {
            return;
        }

        InordenValores(nodo.Izquierdo, destino, ref i);
        destino[i++] = nodo.Valor;
        InordenValores(nodo.Derecho, destino, ref i);
    }

    /// <summary>Claves en orden RAIZ - IZQUIERDO - DERECHO. O(n).</summary>
    private static void Preorden<TClave, TValor>(NodoAvl<TClave, TValor>? nodo, TClave[] destino, ref int i)
    {
        if (nodo is null)
        {
            return;
        }

        destino[i++] = nodo.Clave;
        Preorden(nodo.Izquierdo, destino, ref i);
        Preorden(nodo.Derecho, destino, ref i);
    }

    /// <summary>Claves en orden IZQUIERDO - DERECHO - RAIZ. O(n).</summary>
    private static void Postorden<TClave, TValor>(NodoAvl<TClave, TValor>? nodo, TClave[] destino, ref int i)
    {
        if (nodo is null)
        {
            return;
        }

        Postorden(nodo.Izquierdo, destino, ref i);
        Postorden(nodo.Derecho, destino, ref i);
        destino[i++] = nodo.Clave;
    }

    /// <summary>Claves en [desde, hasta] en orden ascendente; solo baja a los subarboles que pueden tenerlas. O(log n + k).</summary>
    public static void Rango<TClave, TValor>(
        NodoAvl<TClave, TValor>? nodo, (TClave Desde, TClave Hasta) rango, IComparer<TClave> comparador, ArregloDinamico<TClave> resultado)
    {
        if (nodo is null)
        {
            return;
        }

        int contraDesde = comparador.Compare(nodo.Clave, rango.Desde);
        int contraHasta = comparador.Compare(nodo.Clave, rango.Hasta);
        if (contraDesde > 0)
        {
            Rango(nodo.Izquierdo, rango, comparador, resultado); // puede haber claves del rango a la izquierda
        }

        if (contraDesde >= 0 && contraHasta <= 0)
        {
            resultado.Agregar(nodo.Clave);
        }

        if (contraHasta < 0)
        {
            Rango(nodo.Derecho, rango, comparador, resultado); // puede haber claves del rango a la derecha
        }
    }
}
