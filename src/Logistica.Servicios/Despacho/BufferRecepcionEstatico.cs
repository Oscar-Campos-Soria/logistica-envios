using Logistica.Estructuras.Excepciones;
using Logistica.Estructuras.Lineales;

namespace Logistica.Servicios.Despacho;

/// <summary>
/// Buffer de recepcion ESTATICO sobre una <see cref="ColaCircular{T}"/> de capacidad fija.
/// </summary>
/// <remarks>
/// <para><b>Memoria.</b> Reserva desde el inicio un solo arreglo de <c>capacidad</c> casillas: para tipos por
/// referencia, capacidad x 8 bytes (en 64 bits) mas el encabezado del arreglo, se use o no. A cambio NO hace ninguna
/// asignacion de memoria por insercion (cero presion sobre el recolector de basura) y el consumo tiene TOPE conocido.</para>
/// <para><b>Contrapresion (back-pressure).</b> Si el buffer esta lleno, <see cref="Recibir"/> lanza
/// <see cref="DesbordamientoException"/> y el elemento NO entra: el productor debe esperar o rechazar la captura en vez
/// de que el sistema crezca sin control.</para>
/// <para><b>Cuando conviene.</b> Cuando los picos de recepcion estan acotados y se conoce el maximo razonable (p. ej. el
/// cupo de pedidos por turno), o cuando se quiere un consumo de memoria predecible.</para>
/// <para>Recibir, Extraer, Contar y EstaVacio: O(1) en tiempo; espacio O(capacidad).</para>
/// </remarks>
/// <typeparam name="T">Tipo de los elementos.</typeparam>
public sealed class BufferRecepcionEstatico<T> : IBufferRecepcion<T>
{
    private readonly ColaCircular<T> _cola;

    /// <summary>Crea el buffer con capacidad fija.</summary>
    /// <remarks>Tiempo O(capacidad), espacio O(capacidad).</remarks>
    /// <param name="capacidad">Maximo de elementos en espera; mayor que 0.</param>
    /// <exception cref="ArgumentOutOfRangeException">Si la capacidad no es positiva.</exception>
    public BufferRecepcionEstatico(int capacidad)
    {
        _cola = new ColaCircular<T>(capacidad);
    }

    /// <summary>Capacidad fija del buffer.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public int Capacidad => _cola.Capacidad;

    /// <summary>Indica si el buffer alcanzo su capacidad.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public bool EstaLleno => _cola.EstaLlena;

    /// <inheritdoc/>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public int Contar => _cola.Contar;

    /// <inheritdoc/>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public bool EstaVacio => _cola.EstaVacia;

    /// <summary>Recibe un elemento; si el buffer esta lleno lo rechaza (contrapresion).</summary>
    /// <remarks>Tiempo O(1), espacio O(1) (sin asignaciones).</remarks>
    /// <param name="elemento">Elemento recibido.</param>
    /// <exception cref="DesbordamientoException">Si el buffer esta lleno (el elemento no entra).</exception>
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

        return new VistaBuffer<T>(elementos, _cola.Capacidad, _cola.IndiceFrente);
    }
}
