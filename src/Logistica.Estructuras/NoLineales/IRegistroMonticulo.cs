namespace Logistica.Estructuras.NoLineales;

/// <summary>Receptor opcional de la traza de la cola de prioridad (sin eventos de C#).</summary>
internal interface IRegistroMonticulo
{
    /// <summary>Empieza una operacion (para Encolar, el nuevo ya esta en la ultima posicion).</summary>
    void Iniciar(OperacionMonticulo operacion);

    /// <summary>Una comparacion o un intercambio.</summary>
    void Registrar(PasoMonticulo paso);

    /// <summary>Termino la operacion.</summary>
    void Terminar();
}
