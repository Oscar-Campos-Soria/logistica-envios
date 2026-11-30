namespace Logistica.Estructuras.NoLineales.Arboles;

/// <summary>Una rotacion del AVL registrada por la traza.</summary>
/// <param name="Tipo">II, DD, ID o DI.</param>
/// <param name="NodoDesbalanceado">Clave del nodo cuyo factor de balance salio de {-1, 0, 1}.</param>
/// <param name="FactorBalance">Factor que la disparo (+2 cargado a la izquierda, -2 a la derecha).</param>
/// <param name="Pivote">Clave del nodo que queda como raiz del subarbol tras la rotacion.</param>
public readonly record struct RotacionAvl<TClave>(TipoRotacion Tipo, TClave NodoDesbalanceado, int FactorBalance, TClave Pivote);
