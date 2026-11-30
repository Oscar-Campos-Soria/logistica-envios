using System.Diagnostics.CodeAnalysis;

namespace Logistica.Estructuras.Contratos;

/// <summary>
/// Contrato de un diccionario clave-valor con claves unicas. Se usara en el Catalogo de guias.
/// Implementaciones: <c>TablaHash</c> (encadenamiento separado), <c>ArbolAvl</c> (ABB autobalanceado)
/// y <c>ArbolBinarioBusqueda</c> (ABB simple, solo para comparar en el benchmark).
/// </summary>
/// <remarks>
/// Las complejidades dependen de la implementacion; cada clase documenta las suyas:
/// TablaHash O(1) promedio / O(n) peor caso; ArbolAvl O(log n) garantizado;
/// ArbolBinarioBusqueda O(log n) promedio / O(n) peor caso (claves ordenadas).
/// Las claves <c>null</c> se rechazan con <see cref="ArgumentNullException"/>.
/// </remarks>
/// <typeparam name="TClave">Tipo de la clave (no nula).</typeparam>
/// <typeparam name="TValor">Tipo del valor asociado.</typeparam>
public interface IDiccionario<TClave, TValor> : IEnumerable<ParClaveValor<TClave, TValor>>
    where TClave : notnull
{
    /// <summary>Numero de pares almacenados.</summary>
    int Contar { get; }

    /// <summary>Indica si el diccionario no contiene pares.</summary>
    bool EstaVacia { get; }

    /// <summary>
    /// Lectura: devuelve el valor asociado (lanza <c>ClaveNoEncontradaException</c> si no existe).
    /// Escritura: inserta el par si la clave no existe o reemplaza su valor si ya existe.
    /// </summary>
    /// <param name="clave">Clave.</param>
    TValor this[TClave clave] { get; set; }

    /// <summary>Agrega un par nuevo. Lanza <c>ClaveDuplicadaException</c> si la clave ya existe.</summary>
    /// <param name="clave">Clave unica.</param>
    /// <param name="valor">Valor asociado.</param>
    void Agregar(TClave clave, TValor valor);

    /// <summary>Devuelve el valor asociado. Lanza <c>ClaveNoEncontradaException</c> si la clave no existe.</summary>
    /// <param name="clave">Clave a buscar.</param>
    /// <returns>El valor asociado.</returns>
    TValor Obtener(TClave clave);

    /// <summary>Intenta obtener el valor asociado sin lanzar excepcion.</summary>
    /// <param name="clave">Clave a buscar.</param>
    /// <param name="valor">Valor encontrado; indefinido si devuelve <c>false</c>.</param>
    /// <returns><c>true</c> si la clave existe.</returns>
    bool IntentarObtener(TClave clave, [MaybeNullWhen(false)] out TValor valor);

    /// <summary>Indica si la clave existe.</summary>
    /// <param name="clave">Clave a buscar.</param>
    /// <returns><c>true</c> si la clave existe.</returns>
    bool Contiene(TClave clave);

    /// <summary>Elimina el par con la clave indicada, si existe.</summary>
    /// <param name="clave">Clave a eliminar.</param>
    /// <returns><c>true</c> si se elimino; <c>false</c> si la clave no existia.</returns>
    bool Eliminar(TClave clave);

    /// <summary>Devuelve una copia de todas las claves en un arreglo nuevo.</summary>
    /// <returns>Arreglo con las claves (ordenadas en los arboles; sin orden definido en la tabla hash).</returns>
    TClave[] Claves();

    /// <summary>Devuelve una copia de todos los valores en un arreglo nuevo, en el mismo orden que <see cref="Claves"/>.</summary>
    /// <returns>Arreglo con los valores.</returns>
    TValor[] Valores();

    /// <summary>Elimina todos los pares.</summary>
    void Limpiar();
}
