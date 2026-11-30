namespace Logistica.Estructuras.NoLineales.Hash;

/// <summary>
/// Nodo de la cadena (lista enlazada simple) de una cubeta de la <see cref="TablaHash{TClave, TValor}"/>.
/// Guarda tambien la dispersion ya calculada para no recalcularla al hacer rehash y para descartar
/// rapido claves distintas antes de llamar al comparador de igualdad.
/// </summary>
/// <remarks>Espacio O(1) por nodo: clave, valor, dispersion (4 bytes) y una referencia.</remarks>
/// <typeparam name="TClave">Tipo de la clave.</typeparam>
/// <typeparam name="TValor">Tipo del valor.</typeparam>
internal sealed class NodoHash<TClave, TValor>
{
    public NodoHash(TClave clave, TValor valor, uint dispersion, NodoHash<TClave, TValor>? siguiente)
    {
        Clave = clave;
        Valor = valor;
        Dispersion = dispersion;
        Siguiente = siguiente;
    }

    public TClave Clave { get; set; }

    public TValor Valor { get; set; }

    public uint Dispersion { get; }

    public NodoHash<TClave, TValor>? Siguiente { get; set; }
}
