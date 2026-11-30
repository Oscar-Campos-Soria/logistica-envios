namespace Logistica.Estructuras.NoLineales.Arboles;

/// <summary>
/// Rebalanceo del <see cref="ArbolAvl{TClave, TValor}"/>: alturas, factor de balance y las cuatro rotaciones
/// (II, DD, ID, DI). Separado del arbol para que este solo se ocupe de buscar, insertar y eliminar.
/// </summary>
/// <remarks>Todas las operaciones son O(1) en tiempo y espacio.</remarks>
internal static class BalanceoAvl
{
    /// <summary>
    /// Actualiza la altura y, si el factor de balance sale de {-1, 0, 1}, aplica la rotacion que corresponde. Si hay
    /// <paramref name="registro"/>, le avisa ANTES de rotar (tipo, nodo desbalanceado, factor y pivote).
    /// </summary>
    /// <remarks>
    /// O(1). Sin traza (<paramref name="registro"/> = <c>null</c>) el unico costo extra es comparar con <c>null</c>:
    /// <c>registro?.Registrar(...)</c> no evalua sus argumentos, asi que no se crea ningun objeto.
    /// </remarks>
    public static NodoAvl<TClave, TValor> Balancear<TClave, TValor>(NodoAvl<TClave, TValor> nodo, IRegistroRotaciones<TClave>? registro = null)
    {
        ActualizarAltura(nodo);
        int balance = FactorBalance(nodo);
        if (balance > 1)
        {
            // Cargado a la izquierda.
            NodoAvl<TClave, TValor> izquierdo = nodo.Izquierdo!;
            if (FactorBalance(izquierdo) < 0)
            {
                // Caso ID (izquierda-derecha): rotacion doble; el nieto sube a la raiz del subarbol.
                registro?.Registrar(new RotacionAvl<TClave>(TipoRotacion.ID, nodo.Clave, balance, izquierdo.Derecho!.Clave));
                nodo.Izquierdo = RotarIzquierda(izquierdo);
                return RotarDerecha(nodo);
            }

            // Caso II (izquierda-izquierda): rotacion simple a la derecha.
            registro?.Registrar(new RotacionAvl<TClave>(TipoRotacion.II, nodo.Clave, balance, izquierdo.Clave));
            return RotarDerecha(nodo);
        }

        if (balance < -1)
        {
            // Cargado a la derecha.
            NodoAvl<TClave, TValor> derecho = nodo.Derecho!;
            if (FactorBalance(derecho) > 0)
            {
                // Caso DI (derecha-izquierda): rotacion doble; el nieto sube a la raiz del subarbol.
                registro?.Registrar(new RotacionAvl<TClave>(TipoRotacion.DI, nodo.Clave, balance, derecho.Izquierdo!.Clave));
                nodo.Derecho = RotarDerecha(derecho);
                return RotarIzquierda(nodo);
            }

            // Caso DD (derecha-derecha): rotacion simple a la izquierda.
            registro?.Registrar(new RotacionAvl<TClave>(TipoRotacion.DD, nodo.Clave, balance, derecho.Clave));
            return RotarIzquierda(nodo);
        }

        return nodo;
    }

    /// <summary>
    /// Rotacion simple a la derecha sobre <paramref name="y"/>:
    /// <code>
    ///       y            x
    ///      / \          / \
    ///     x   C   =>   A   y
    ///    / \              / \
    ///   A   B            B   C
    /// </code>
    /// O(1).
    /// </summary>
    private static NodoAvl<TClave, TValor> RotarDerecha<TClave, TValor>(NodoAvl<TClave, TValor> y)
    {
        NodoAvl<TClave, TValor> x = y.Izquierdo!;
        y.Izquierdo = x.Derecho;
        x.Derecho = y;
        ActualizarAltura(y);
        ActualizarAltura(x);
        return x;
    }

    /// <summary>Rotacion simple a la izquierda (espejo de <see cref="RotarDerecha{TClave, TValor}"/>). O(1).</summary>
    private static NodoAvl<TClave, TValor> RotarIzquierda<TClave, TValor>(NodoAvl<TClave, TValor> x)
    {
        NodoAvl<TClave, TValor> y = x.Derecho!;
        x.Derecho = y.Izquierdo;
        y.Izquierdo = x;
        ActualizarAltura(x);
        ActualizarAltura(y);
        return y;
    }

    /// <summary>Altura del subarbol (0 si es vacio). O(1).</summary>
    public static int AlturaDe<TClave, TValor>(NodoAvl<TClave, TValor>? nodo) => nodo?.Altura ?? 0;

    /// <summary>Altura del subarbol izquierdo menos la del derecho. O(1).</summary>
    public static int FactorBalance<TClave, TValor>(NodoAvl<TClave, TValor> nodo) => AlturaDe(nodo.Izquierdo) - AlturaDe(nodo.Derecho);

    private static void ActualizarAltura<TClave, TValor>(NodoAvl<TClave, TValor> nodo)
    {
        int izquierda = AlturaDe(nodo.Izquierdo);
        int derecha = AlturaDe(nodo.Derecho);
        nodo.Altura = 1 + (izquierda > derecha ? izquierda : derecha);
    }
}
