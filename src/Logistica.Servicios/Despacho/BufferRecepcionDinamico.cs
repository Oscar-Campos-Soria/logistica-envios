using Logistica.Estructuras.Excepciones;
using Logistica.Estructuras.Lineales;

namespace Logistica.Servicios.Despacho;

/// <summary>
/// Buffer de recepcion DINAMICO sobre una <see cref="ColaEnlazada{T}"/> sin limite.
/// </summary>
/// <remarks>
/// <para><b>Memoria.</b> Empieza practicamente vacio (O(1)) y crece UN NODO por elemento recibido. Cada nodo es un
/// objeto en el monton: encabezado de objeto (~16 bytes en 64 bits) + la referencia al valor (8) + la referencia al
/// siguiente (8), ~32 bytes por elemento frente a los 8 de una casilla del arreglo estatico. Ademas, cada insercion es
/// una asignacion que el recolector de basura tendra que liberar.</para>
/// <para><b>Sin tope.</b> Nunca rechaza elementos; el limite real es la memoria del proceso. No aplica contrapresion:
/// si se recibe mas rapido de lo que se procesa, crece sin control.</para>
/// <para><b>Cuando conviene.</b> Con volumen de recepcion IMPREDECIBLE (campanas, temporada alta) en el que rechazar
/// un pedido es peor que consumir mas memoria, o cuando el volumen tipico es bajo y reservar un arreglo grande
/// desperdiciaria memoria.</para>
/// <para>Recibir, Extraer, Contar y EstaVacio: O(1) en tiempo; espacio O(n).</para>
/// </remarks>
/// <typeparam name="T">Tipo de los elementos.</typeparam>
public sealed class BufferRecepcionDinamico<T> : IBufferRecepcion<T>
{
    private readonly ColaEnlazada<T> _cola = new();

    /// <inheritdoc/>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public int Contar => _cola.Contar;

    /// <inheritdoc/>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public bool EstaVacio => _cola.EstaVacia;

    /// <summary>Recibe un elemento (siempre cabe).</summary>
    /// <remarks>Tiempo O(1), espacio O(1) (un nodo nuevo).</remarks>
    /// <param name="elemento">Elemento recibido.</param>
    public void Recibir(T elemento) => _cola.Encolar(elemento);

    /// <inheritdoc/>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    /// <exception cref="EstructuraVaciaException">Si el buffer esta vacio.</exception>
    public T Extraer() => _cola.Desencolar();

    /// <inheritdoc/>
    public VistaBuffer<T> Vista()
    {
        var elementos = new T[_cola.Contar];
        int i = 0;
        foreach (T elemento in _cola)
        {
            elementos[i++] = elemento;
        }

        return new VistaBuffer<T>(elementos, null, null);
    }
}
