namespace Logistica.Estructuras.NoLineales.Arboles;

/// <summary>
/// Nodo del <see cref="ArbolAvl{TClave, TValor}"/>. <see cref="Altura"/> es el numero de NODOS del camino
/// mas largo desde este nodo hasta una hoja (una hoja tiene altura 1; el subarbol vacio, 0).
/// </summary>
/// <remarks>Espacio O(1) por nodo: clave, valor, dos referencias y un entero.</remarks>
/// <typeparam name="TClave">Tipo de la clave.</typeparam>
/// <typeparam name="TValor">Tipo del valor.</typeparam>
internal sealed class NodoAvl<TClave, TValor>
{
    public NodoAvl(TClave clave, TValor valor)
    {
        Clave = clave;
        Valor = valor;
        Altura = 1;
    }

    public TClave Clave { get; set; }

    public TValor Valor { get; set; }

    public NodoAvl<TClave, TValor>? Izquierdo { get; set; }

    public NodoAvl<TClave, TValor>? Derecho { get; set; }

    public int Altura { get; set; }
}
