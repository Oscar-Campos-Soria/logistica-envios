using Logistica.Estructuras.Lineales;

namespace Logistica.Estructuras.NoLineales.Arboles;

/// <summary>Nodo del <see cref="ArbolBinarioBusqueda{TClave, TValor}"/>: clave, valor y dos hijos (sin altura).</summary>
/// <remarks>Espacio O(1) por nodo: clave, valor y dos referencias.</remarks>
/// <typeparam name="TClave">Tipo de la clave.</typeparam>
/// <typeparam name="TValor">Tipo del valor.</typeparam>
internal sealed class NodoAbb<TClave, TValor>
{
    public NodoAbb(TClave clave, TValor valor)
    {
        Clave = clave;
        Valor = valor;
    }

    public TClave Clave { get; set; }

    public TValor Valor { get; set; }

    public NodoAbb<TClave, TValor>? Izquierdo { get; set; }

    public NodoAbb<TClave, TValor>? Derecho { get; set; }

    /// <summary>Suelta hijos, clave y valor de un nodo ya quitado del arbol (no retiene referencias). O(1).</summary>
    public void Desenlazar()
    {
        Izquierdo = null;
        Derecho = null;
        Clave = default!;
        Valor = default!;
    }

    /// <summary>
    /// Altura en niveles del subarbol con raiz <paramref name="raiz"/> (0 si es vacio). Recorrido iterativo con
    /// <see cref="Pila{T}"/> propia porque estos nodos no guardan su altura.
    /// </summary>
    /// <remarks>Tiempo O(n), espacio O(h) de la pila (O(n) si el arbol degenero).</remarks>
    public static int AlturaSubarbol(NodoAbb<TClave, TValor>? raiz)
    {
        if (raiz is null)
        {
            return 0;
        }

        int maxima = 0;
        var pendientes = new Pila<(NodoAbb<TClave, TValor> Nodo, int Nivel)>();
        pendientes.Apilar((raiz, 1));
        while (!pendientes.EstaVacia)
        {
            (NodoAbb<TClave, TValor> nodo, int nivel) = pendientes.Desapilar();
            if (nivel > maxima)
            {
                maxima = nivel;
            }

            if (nodo.Izquierdo is not null)
            {
                pendientes.Apilar((nodo.Izquierdo, nivel + 1));
            }

            if (nodo.Derecho is not null)
            {
                pendientes.Apilar((nodo.Derecho, nivel + 1));
            }
        }

        return maxima;
    }
}
