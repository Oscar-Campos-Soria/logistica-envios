using System.Diagnostics.CodeAnalysis;

namespace Logistica.Estructuras.Contratos;

/// <summary>
/// Contrato de un diccionario clave-valor con claves unicas.
/// Implementaciones previstas: TablaHash (encadenamiento) y ArbolBinarioBusqueda.
/// Se usara en el Catalogo de guias. Las complejidades indicadas son las de la
/// TablaHash (caso promedio / peor caso); el ABB documentara las suyas.
/// </summary>
/// <typeparam name="TClave">Tipo de la clave (no nula).</typeparam>
/// <typeparam name="TValor">Tipo del valor asociado.</typeparam>
public interface IDiccionario<TClave, TValor>
    where TClave : notnull
{
    /// <summary>Numero de pares almacenados. Tiempo O(1), espacio O(1).</summary>
    int Cantidad { get; }

    /// <summary>Indica si el diccionario no contiene pares. Tiempo O(1), espacio O(1).</summary>
    bool EstaVacia { get; }

    /// <summary>
    /// Agrega un par nuevo.
    /// Tiempo O(1) promedio, O(n) peor caso; espacio O(1) adicional por par.
    /// Lanza <c>ClaveDuplicadaException</c> si la clave ya existe.
    /// </summary>
    /// <param name="clave">Clave unica.</param>
    /// <param name="valor">Valor asociado.</param>
    void Agregar(TClave clave, TValor valor);

    /// <summary>
    /// Inserta el par o reemplaza el valor si la clave ya existe.
    /// Tiempo O(1) promedio, O(n) peor caso; espacio O(1).
    /// </summary>
    /// <param name="clave">Clave.</param>
    /// <param name="valor">Valor nuevo.</param>
    void AgregarOActualizar(TClave clave, TValor valor);

    /// <summary>
    /// Devuelve el valor asociado a la clave.
    /// Tiempo O(1) promedio, O(n) peor caso; espacio O(1).
    /// Lanza <c>ClaveNoEncontradaException</c> si la clave no existe.
    /// </summary>
    /// <param name="clave">Clave a buscar.</param>
    /// <returns>El valor asociado.</returns>
    TValor Obtener(TClave clave);

    /// <summary>
    /// Intenta obtener el valor asociado sin lanzar excepcion.
    /// Tiempo O(1) promedio, O(n) peor caso; espacio O(1).
    /// </summary>
    /// <param name="clave">Clave a buscar.</param>
    /// <param name="valor">Valor encontrado; indefinido si devuelve <c>false</c>.</param>
    /// <returns><c>true</c> si la clave existe.</returns>
    bool IntentarObtener(TClave clave, [MaybeNullWhen(false)] out TValor valor);

    /// <summary>
    /// Indica si la clave existe.
    /// Tiempo O(1) promedio, O(n) peor caso; espacio O(1).
    /// </summary>
    /// <param name="clave">Clave a buscar.</param>
    /// <returns><c>true</c> si la clave existe.</returns>
    bool Contiene(TClave clave);

    /// <summary>
    /// Elimina el par con la clave indicada.
    /// Tiempo O(1) promedio, O(n) peor caso; espacio O(1).
    /// Lanza <c>ClaveNoEncontradaException</c> si la clave no existe.
    /// </summary>
    /// <param name="clave">Clave a eliminar.</param>
    void Eliminar(TClave clave);

    /// <summary>
    /// Devuelve una copia de todas las claves en un arreglo nuevo.
    /// Tiempo O(n + m) (m = cubetas en la TablaHash), espacio O(n).
    /// </summary>
    /// <returns>Arreglo con las claves.</returns>
    TClave[] ObtenerClaves();

    /// <summary>Elimina todos los pares. Tiempo O(m), espacio O(1).</summary>
    void Limpiar();
}
