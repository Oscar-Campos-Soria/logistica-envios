using System.Diagnostics.CodeAnalysis;
using Logistica.Dominio.Entidades;
using Logistica.Dominio.Enumeraciones;
using Logistica.Dominio.Excepciones;
using Logistica.Estructuras.Excepciones;
using Logistica.Estructuras.NoLineales;
using Logistica.Estructuras.NoLineales.Hash;
using Logistica.Servicios.Comun;

namespace Logistica.Servicios.Despacho;

/// <summary>
/// Despacho priorizado en dos etapas: (1) los pedidos llegan a un BUFFER FIFO de recepcion
/// (<see cref="IBufferRecepcion{T}"/>); (2) <see cref="ProcesarRecepcion"/> los pasa a una COLA DE PRIORIDAD
/// (monticulo binario minimo) ordenada por <see cref="ClavePrioridadDespacho"/>: Express antes que Estandar, y dentro
/// de la misma prioridad, por fecha de registro y folio.
/// </summary>
/// <remarks>
/// <para>Un indice <see cref="TablaHash{TClave, TValor}"/> folio -&gt; pedido impide recibir o reencolar dos veces el
/// mismo pedido mientras esta en el buffer o en la cola (O(1) promedio).</para>
/// <para><b>Pedidos cancelados mientras esperan.</b> Si un pedido cambia de estado (p. ej. se cancela) mientras esta
/// en el buffer o en la cola, no se busca para sacarlo (el monticulo no permite borrar en medio de forma eficiente):
/// se DESCARTA de forma perezosa cuando llega al frente (<see cref="PedidosDescartados"/>), igual que las entradas
/// obsoletas de Dijkstra. Por eso <see cref="PendientesEnCola"/> puede incluir pedidos que se descartaran.</para>
/// </remarks>
public sealed class ServicioDespacho
{
    private readonly IBufferRecepcion<Pedido> _buffer;
    private readonly IReloj _reloj;
    private readonly ColaPrioridad<Pedido, ClavePrioridadDespacho> _cola = new();
    private readonly TablaHash<long, Pedido> _activos = new();

    /// <summary>Crea el servicio con el buffer de recepcion elegido (estatico o dinamico).</summary>
    /// <param name="buffer">Buffer de recepcion.</param>
    /// <param name="reloj">Reloj para fechar los despachos.</param>
    /// <exception cref="ArgumentNullException">Si algun argumento es <c>null</c>.</exception>
    public ServicioDespacho(IBufferRecepcion<Pedido> buffer, IReloj reloj)
    {
        _buffer = buffer ?? throw new ArgumentNullException(nameof(buffer));
        _reloj = reloj ?? throw new ArgumentNullException(nameof(reloj));
    }

    /// <summary>Pedidos esperando en el buffer de recepcion.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public int PendientesEnBuffer => _buffer.Contar;

    /// <summary>Entradas en la cola de prioridad (incluye las que se descartaran perezosamente al llegar al frente).</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public int PendientesEnCola => _cola.Contar;

    /// <summary>Pedidos descartados porque cambiaron de estado (p. ej. cancelados) mientras esperaban.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public int PedidosDescartados { get; private set; }

    /// <summary>Momento del ultimo despacho, o <c>null</c> si aun no se despacha ninguno.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public DateTime? FechaUltimoDespacho { get; private set; }

    /// <summary>Recibe un pedido recien registrado en el buffer de recepcion.</summary>
    /// <remarks>Tiempo O(1) promedio, espacio O(1) (O(1) por nodo si el buffer es dinamico).</remarks>
    /// <param name="pedido">Pedido en estado <see cref="EstadoPedido.Registrado"/>.</param>
    /// <exception cref="ArgumentNullException">Si el pedido es <c>null</c>.</exception>
    /// <exception cref="ReglaDeNegocioException">Si no esta en estado Registrado o ya fue recibido.</exception>
    /// <exception cref="DesbordamientoException">Si el buffer estatico esta lleno (contrapresion; el pedido no entra).</exception>
    public void RecibirPedido(Pedido pedido)
    {
        ArgumentNullException.ThrowIfNull(pedido);
        if (pedido.Estado != EstadoPedido.Registrado)
        {
            throw new ReglaDeNegocioException($"Solo se reciben pedidos Registrados; el pedido {pedido.Folio} esta {pedido.Estado}.");
        }

        if (_activos.Contiene(pedido.Folio))
        {
            throw new ReglaDeNegocioException($"El pedido {pedido.Folio} ya esta en el buffer o en la cola de despacho.");
        }

        _buffer.Recibir(pedido); // si el buffer esta lleno, lanza y no se registra nada
        _activos.Agregar(pedido.Folio, pedido);
    }

    /// <summary>
    /// Vacia el buffer: cada pedido pasa a <see cref="EstadoPedido.EnColaDespacho"/> y entra a la cola de prioridad.
    /// Los que ya no estan Registrados (cancelados en el buffer) se descartan.
    /// </summary>
    /// <remarks>Tiempo O(b log n), con b = pedidos en el buffer y n = pedidos en la cola; espacio O(b) amortizado.</remarks>
    /// <returns>Numero de pedidos que entraron a la cola.</returns>
    public int ProcesarRecepcion()
    {
        int procesados = 0;
        while (!_buffer.EstaVacio)
        {
            Pedido pedido = _buffer.Extraer();
            if (pedido.Estado != EstadoPedido.Registrado)
            {
                _activos.Eliminar(pedido.Folio);
                PedidosDescartados++;
                continue;
            }

            pedido.CambiarEstado(EstadoPedido.EnColaDespacho);
            _cola.Encolar(pedido, ClavePrioridadDespacho.De(pedido));
            procesados++;
        }

        return procesados;
    }

    /// <summary>Devuelve el siguiente pedido a despachar sin sacarlo de la cola.</summary>
    /// <remarks>Tiempo O(1) (O(d log n) si hay d pedidos por descartar al frente), espacio O(1).</remarks>
    /// <returns>El pedido de mayor prioridad.</returns>
    /// <exception cref="EstructuraVaciaException">Si no hay pedidos en la cola de despacho.</exception>
    public Pedido VerSiguiente()
    {
        DescartarObsoletosDelFrente();
        if (_cola.EstaVacia)
        {
            throw new EstructuraVaciaException("No hay pedidos en la cola de despacho.");
        }

        return _cola.VerFrente();
    }

    /// <summary>Saca el pedido de mayor prioridad y lo pasa a <see cref="EstadoPedido.Despachado"/>.</summary>
    /// <remarks>Tiempo O(log n), espacio O(1).</remarks>
    /// <returns>El pedido despachado.</returns>
    /// <exception cref="EstructuraVaciaException">Si no hay pedidos en la cola de despacho.</exception>
    public Pedido DespacharSiguiente()
    {
        DescartarObsoletosDelFrente();
        if (_cola.EstaVacia)
        {
            throw new EstructuraVaciaException("No hay pedidos en la cola de despacho.");
        }

        Pedido pedido = _cola.Desencolar();
        pedido.CambiarEstado(EstadoPedido.Despachado);
        _activos.Eliminar(pedido.Folio);
        FechaUltimoDespacho = _reloj.Ahora;
        return pedido;
    }

    /// <summary>
    /// Devuelve a la cola un pedido que ya esta en <see cref="EstadoPedido.EnColaDespacho"/> (lo usa el deshacer de un
    /// despacho). Como la clave es determinista (prioridad, fecha, folio), recupera exactamente su posicion relativa.
    /// </summary>
    /// <remarks>Tiempo O(log n), espacio O(1) amortizado.</remarks>
    /// <param name="pedido">Pedido a reencolar.</param>
    /// <exception cref="ArgumentNullException">Si el pedido es <c>null</c>.</exception>
    /// <exception cref="ReglaDeNegocioException">Si no esta en EnColaDespacho o ya esta en el buffer o en la cola.</exception>
    public void Reencolar(Pedido pedido)
    {
        ArgumentNullException.ThrowIfNull(pedido);
        if (pedido.Estado != EstadoPedido.EnColaDespacho)
        {
            throw new ReglaDeNegocioException($"Solo se reencolan pedidos EnColaDespacho; el pedido {pedido.Folio} esta {pedido.Estado}.");
        }

        if (_activos.Contiene(pedido.Folio))
        {
            throw new ReglaDeNegocioException($"El pedido {pedido.Folio} ya esta en el buffer o en la cola de despacho.");
        }

        _cola.Encolar(pedido, ClavePrioridadDespacho.De(pedido));
        _activos.Agregar(pedido.Folio, pedido);
    }

    /// <summary>Intenta ver el siguiente pedido a despachar sin lanzar excepcion si la cola esta vacia.</summary>
    /// <remarks>Tiempo O(1) (O(d log n) si hay d pedidos por descartar al frente), espacio O(1).</remarks>
    /// <param name="pedido">Pedido de mayor prioridad; indefinido si devuelve <c>false</c>.</param>
    /// <returns><c>true</c> si hay pedidos en la cola.</returns>
    public bool IntentarVerSiguiente([MaybeNullWhen(false)] out Pedido pedido)
    {
        DescartarObsoletosDelFrente();
        if (_cola.EstaVacia)
        {
            pedido = null;
            return false;
        }

        pedido = _cola.VerFrente();
        return true;
    }

    /// <summary>
    /// Cancela un pedido que espera en el buffer (Registrado) o en la cola (EnColaDespacho). No se busca dentro del
    /// monticulo: el pedido queda fisicamente donde estaba y se descartara al llegar al frente.
    /// </summary>
    /// <remarks>Tiempo O(1) promedio, espacio O(1).</remarks>
    /// <param name="folio">Folio del pedido.</param>
    /// <param name="estadoAnterior">Estado que tenia (Registrado o EnColaDespacho); lo necesita el deshacer.</param>
    /// <returns>El pedido cancelado.</returns>
    /// <exception cref="ClaveNoEncontradaException">Si el folio no esta en el buffer ni en la cola.</exception>
    /// <exception cref="Dominio.Excepciones.TransicionEstadoInvalidaException">Si el pedido ya estaba cancelado.</exception>
    public Pedido Cancelar(long folio, out EstadoPedido estadoAnterior)
    {
        if (!_activos.IntentarObtener(folio, out Pedido? pedido))
        {
            throw new ClaveNoEncontradaException($"El pedido {folio} no esta en el buffer ni en la cola de despacho.");
        }

        estadoAnterior = pedido.CambiarEstado(EstadoPedido.Cancelado);
        return pedido;
    }

    /// <summary>
    /// Deshace una cancelacion. Si el pedido todavia esta fisicamente en el buffer o en el monticulo (aun no llegaba
    /// al frente), basta restaurar su estado y conserva su lugar. Si ya se DESCARTO, se reinserta de verdad: en la
    /// cola de prioridad si estaba EnColaDespacho (recupera su posicion por la clave determinista) o al final del
    /// buffer si estaba Registrado.
    /// </summary>
    /// <remarks>Tiempo O(log n) en el peor caso, espacio O(1) amortizado. Si la reinsercion falla, el pedido sigue Cancelado.</remarks>
    /// <param name="pedido">Pedido cancelado.</param>
    /// <param name="estadoAnterior">Estado que devolvio <see cref="Cancelar"/>.</param>
    /// <exception cref="ArgumentNullException">Si el pedido es <c>null</c>.</exception>
    /// <exception cref="ReglaDeNegocioException">Si el pedido no esta Cancelado o el estado anterior no es Registrado ni EnColaDespacho.</exception>
    /// <exception cref="DesbordamientoException">Si hay que devolverlo a un buffer estatico lleno (sigue Cancelado).</exception>
    public void RestaurarCancelacion(Pedido pedido, EstadoPedido estadoAnterior)
    {
        ArgumentNullException.ThrowIfNull(pedido);
        if (pedido.Estado != EstadoPedido.Cancelado)
        {
            throw new ReglaDeNegocioException($"No se puede restaurar: el pedido {pedido.Folio} esta {pedido.Estado}, no Cancelado.");
        }

        if (estadoAnterior is not (EstadoPedido.Registrado or EstadoPedido.EnColaDespacho))
        {
            throw new ReglaDeNegocioException($"Solo se restauran cancelaciones de pedidos Registrados o EnColaDespacho (recibido: {estadoAnterior}).");
        }

        if (_activos.Contiene(pedido.Folio))
        {
            pedido.CambiarEstadoPorReversion(estadoAnterior); // sigue fisicamente en su lugar
            return;
        }

        // Ya se descarto: hay que reinsertarlo de verdad.
        pedido.CambiarEstadoPorReversion(estadoAnterior);
        try
        {
            if (estadoAnterior == EstadoPedido.EnColaDespacho)
            {
                Reencolar(pedido);
            }
            else
            {
                _buffer.Recibir(pedido);
                _activos.Agregar(pedido.Folio, pedido);
            }
        }
        catch
        {
            pedido.CambiarEstadoPorReversion(EstadoPedido.Cancelado); // no dejarlo a medias
            throw;
        }
    }

    private void DescartarObsoletosDelFrente()
    {
        while (!_cola.EstaVacia && _cola.VerFrente().Estado != EstadoPedido.EnColaDespacho)
        {
            Pedido obsoleto = _cola.Desencolar();
            _activos.Eliminar(obsoleto.Folio);
            PedidosDescartados++;
        }
    }
}
