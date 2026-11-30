using Logistica.Estructuras.Lineales;

namespace Logistica.Estructuras.NoLineales;

/// <summary>
/// Graba la traza de todas las operaciones de una <see cref="ColaPrioridad{TElemento, TPrioridad}"/> mientras esta activa
/// (desde <see cref="TrazaColaPrioridad.Grabar{TElemento, TPrioridad}"/> hasta <see cref="Dispose"/>).
/// </summary>
/// <remarks>Cada operacion grabada cuesta O(n) adicional por las dos instantaneas del arreglo. No es segura para hilos.</remarks>
/// <typeparam name="TElemento">Tipo del elemento.</typeparam>
/// <typeparam name="TPrioridad">Tipo de la prioridad.</typeparam>
public sealed class GrabacionMonticulo<TElemento, TPrioridad> : IRegistroMonticulo, IDisposable
{
    private readonly ColaPrioridad<TElemento, TPrioridad> _cola;
    private readonly ArregloDinamico<TrazaOperacionMonticulo<TElemento, TPrioridad>> _operaciones = new();
    private readonly ArregloDinamico<PasoMonticulo> _pasos = new();
    private OperacionMonticulo _operacion;
    private EntradaMonticulo<TElemento, TPrioridad>[] _antes = Array.Empty<EntradaMonticulo<TElemento, TPrioridad>>();

    internal GrabacionMonticulo(ColaPrioridad<TElemento, TPrioridad> cola)
    {
        if (cola.RegistroMonticulo is not null)
        {
            throw new ArgumentException("La cola de prioridad ya tiene una grabacion activa.", nameof(cola));
        }

        _cola = cola;
        _cola.RegistroMonticulo = this;
    }

    /// <summary>Operaciones grabadas hasta ahora, en orden.</summary>
    /// <remarks>Tiempo O(k), espacio O(k).</remarks>
    /// <returns>Arreglo nuevo.</returns>
    public TrazaOperacionMonticulo<TElemento, TPrioridad>[] Operaciones() => _operaciones.ACopiaArreglo();

    /// <summary>Deja de grabar: la cola vuelve a operar sin registro (costo cero).</summary>
    public void Dispose()
    {
        if (ReferenceEquals(_cola.RegistroMonticulo, this))
        {
            _cola.RegistroMonticulo = null;
        }
    }

    void IRegistroMonticulo.Iniciar(OperacionMonticulo operacion)
    {
        _operacion = operacion;
        _pasos.Limpiar();
        _antes = _cola.Instantanea();
    }

    void IRegistroMonticulo.Registrar(PasoMonticulo paso) => _pasos.Agregar(paso);

    void IRegistroMonticulo.Terminar() =>
        _operaciones.Agregar(new TrazaOperacionMonticulo<TElemento, TPrioridad>(_operacion, _pasos.ACopiaArreglo(), _antes, _cola.Instantanea()));
}
