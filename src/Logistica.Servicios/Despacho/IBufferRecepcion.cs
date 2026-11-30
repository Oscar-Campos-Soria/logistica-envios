namespace Logistica.Servicios.Despacho;

/// <summary>
/// Buffer FIFO de recepcion: guarda los pedidos tal como llegan, antes de que el despacho los procese y los ordene
/// por prioridad. Desacopla la velocidad de captura de la de procesamiento.
/// </summary>
/// <typeparam name="T">Tipo de los elementos recibidos.</typeparam>
public interface IBufferRecepcion<T>
{
    /// <summary>Numero de elementos en espera.</summary>
    int Contar { get; }

    /// <summary>Indica si no hay elementos en espera.</summary>
    bool EstaVacio { get; }

    /// <summary>Recibe un elemento al final del buffer.</summary>
    /// <param name="elemento">Elemento recibido.</param>
    void Recibir(T elemento);

    /// <summary>Extrae el elemento mas antiguo. Lanza <c>EstructuraVaciaException</c> si el buffer esta vacio.</summary>
    /// <returns>El elemento mas antiguo.</returns>
    T Extraer();

    /// <summary>Foto del contenido en orden FIFO (y, si es circular, capacidad y frente).</summary>
    /// <remarks>Tiempo O(n), espacio O(n).</remarks>
    /// <returns>La vista.</returns>
    VistaBuffer<T> Vista();
}
