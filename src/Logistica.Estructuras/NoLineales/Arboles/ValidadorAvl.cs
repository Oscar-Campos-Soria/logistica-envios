using Logistica.Estructuras.Excepciones;

namespace Logistica.Estructuras.NoLineales.Arboles;

/// <summary>
/// Verificacion de las invariantes de un subarbol AVL: orden ABB estricto contra las cotas de TODOS sus ancestros,
/// altura guardada correcta y factor de balance en {-1, 0, 1}. Usado por <see cref="ArbolAvl{TClave, TValor}.ValidarInvariantes"/>.
/// </summary>
/// <remarks>Tiempo O(n), espacio O(log n) de recursion.</remarks>
internal static class ValidadorAvl
{
    /// <summary>Valida el subarbol (cotas = ancestros mas cercanos por la izquierda y por la derecha; null = sin cota), suma sus nodos a <paramref name="nodos"/> y devuelve su altura real.</summary>
    /// <exception cref="InvarianteVioladaException">Con la descripcion de la primera invariante rota.</exception>
    public static int Validar<TClave, TValor>(
        NodoAvl<TClave, TValor>? nodo,
        (NodoAvl<TClave, TValor>? Inferior, NodoAvl<TClave, TValor>? Superior) cotas,
        IComparer<TClave> comparador,
        ref int nodos)
    {
        (NodoAvl<TClave, TValor>? cotaInferior, NodoAvl<TClave, TValor>? cotaSuperior) = cotas;
        if (nodo is null)
        {
            return 0;
        }

        nodos++;
        if (cotaInferior is not null && comparador.Compare(nodo.Clave, cotaInferior.Clave) <= 0)
        {
            throw new InvarianteVioladaException($"Orden ABB roto: '{nodo.Clave}' no es mayor que su ancestro '{cotaInferior.Clave}'.");
        }

        if (cotaSuperior is not null && comparador.Compare(nodo.Clave, cotaSuperior.Clave) >= 0)
        {
            throw new InvarianteVioladaException($"Orden ABB roto: '{nodo.Clave}' no es menor que su ancestro '{cotaSuperior.Clave}'.");
        }

        int izquierda = Validar(nodo.Izquierdo, (cotaInferior, nodo), comparador, ref nodos);
        int derecha = Validar(nodo.Derecho, (nodo, cotaSuperior), comparador, ref nodos);
        int alturaReal = 1 + (izquierda > derecha ? izquierda : derecha);
        if (nodo.Altura != alturaReal)
        {
            throw new InvarianteVioladaException($"Altura incorrecta en '{nodo.Clave}': guardada {nodo.Altura}, real {alturaReal}.");
        }

        int balance = izquierda - derecha;
        if (balance < -1 || balance > 1)
        {
            throw new InvarianteVioladaException($"Factor de balance {balance} fuera de {{-1, 0, 1}} en '{nodo.Clave}'.");
        }

        return alturaReal;
    }
}
