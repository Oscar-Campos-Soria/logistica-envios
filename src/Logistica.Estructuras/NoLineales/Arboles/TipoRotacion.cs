namespace Logistica.Estructuras.NoLineales.Arboles;

/// <summary>
/// Caso de rebalanceo del AVL, nombrado por el camino del nodo desbalanceado hacia el subarbol mas alto
/// (I = izquierda, D = derecha).
/// </summary>
public enum TipoRotacion
{
    /// <summary>Izquierda-izquierda: rotacion simple a la derecha.</summary>
    II = 0,

    /// <summary>Derecha-derecha: rotacion simple a la izquierda.</summary>
    DD = 1,

    /// <summary>Izquierda-derecha: rotacion doble (izquierda en el hijo, derecha en el nodo).</summary>
    ID = 2,

    /// <summary>Derecha-izquierda: rotacion doble (derecha en el hijo, izquierda en el nodo).</summary>
    DI = 3,
}
