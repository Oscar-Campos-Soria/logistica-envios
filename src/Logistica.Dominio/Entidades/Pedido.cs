using System.Globalization;
using Logistica.Dominio.Enumeraciones;
using Logistica.Dominio.Excepciones;
using Logistica.Estructuras.Lineales;

namespace Logistica.Dominio.Entidades;

/// <summary>
/// Pedido de un cliente: uno o mas paquetes que viajan juntos. Los datos son inmutables; solo cambia el
/// <see cref="Estado"/>, y unicamente por transiciones permitidas en <see cref="TransicionesPedido"/>.
/// </summary>
/// <remarks>
/// Los paquetes se guardan en un <see cref="ArregloDinamico{T}"/> privado y se exponen solo como copia
/// (<see cref="Paquetes"/>), para que nadie pueda agregar o quitar paquetes desde fuera.
/// <see cref="Prioridad"/> y <see cref="PesoTotalKg"/> se calculan una vez en el constructor (los paquetes no cambian).
/// </remarks>
public sealed class Pedido
{
    private readonly ArregloDinamico<Paquete> _paquetes;

    /// <summary>Crea un pedido en estado <see cref="EstadoPedido.Registrado"/>.</summary>
    /// <remarks>Tiempo O(k^2) por la verificacion de guias repetidas (k = paquetes, normalmente pocos); espacio O(k).</remarks>
    /// <param name="folio">Folio mayor que 0.</param>
    /// <param name="cliente">Cliente destinatario.</param>
    /// <param name="paquetes">Al menos un paquete, todos del mismo cliente y con guias distintas. El arreglo se copia.</param>
    /// <param name="fechaRegistro">Fecha de captura (la provee un reloj inyectado; el dominio nunca lee la hora del sistema).</param>
    /// <exception cref="ArgumentNullException">Si el cliente, el arreglo o algun paquete es <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Si el folio no es positivo.</exception>
    /// <exception cref="ArgumentException">Si no hay paquetes, hay guias repetidas, algun paquete es de otro cliente o la fecha es <c>default</c>.</exception>
    public Pedido(long folio, Cliente cliente, Paquete[] paquetes, DateTime fechaRegistro)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(folio);
        ArgumentNullException.ThrowIfNull(cliente);
        ArgumentNullException.ThrowIfNull(paquetes);
        if (paquetes.Length == 0)
        {
            throw new ArgumentException("Un pedido debe tener al menos un paquete.", nameof(paquetes));
        }

        if (fechaRegistro == default)
        {
            throw new ArgumentException("La fecha de registro es obligatoria.", nameof(fechaRegistro));
        }

        _paquetes = new ArregloDinamico<Paquete>(paquetes.Length);
        Prioridad masUrgente = Prioridad.Estandar;
        double pesoTotal = 0;
        for (int i = 0; i < paquetes.Length; i++)
        {
            Paquete paquete = ValidarPaquete(paquetes, i, cliente);
            if (paquete.Prioridad < masUrgente)
            {
                masUrgente = paquete.Prioridad; // menor valor = mas urgente
            }

            pesoTotal += paquete.PesoKg;
            _paquetes.Agregar(paquete);
        }

        Folio = folio;
        Cliente = cliente;
        FechaRegistro = fechaRegistro;
        Prioridad = masUrgente;
        PesoTotalKg = pesoTotal;
        Estado = EstadoPedido.Registrado;
    }

    /// <summary>
    /// Valida <c>paquetes[i]</c>: no nulo, del mismo cliente y con guia distinta a las de <c>paquetes[0..i)</c>.
    /// </summary>
    /// <remarks>Tiempo O(i) por la comparacion de guias (O(p^2) en total para p paquetes, con p pequeno); espacio O(1).</remarks>
    private static Paquete ValidarPaquete(Paquete[] paquetes, int i, Cliente cliente)
    {
        Paquete paquete = paquetes[i] ?? throw new ArgumentNullException(nameof(paquetes), $"El paquete {i} es null.");
        if (paquete.ClienteId != cliente.Id)
        {
            throw new ArgumentException($"El paquete {paquete.NumeroGuia} es del cliente {paquete.ClienteId}, no del {cliente.Id}.", nameof(paquetes));
        }

        for (int j = 0; j < i; j++)
        {
            if (string.Equals(paquetes[j].NumeroGuia, paquete.NumeroGuia, StringComparison.Ordinal))
            {
                throw new ArgumentException($"La guia {paquete.NumeroGuia} esta repetida en el pedido.", nameof(paquetes));
            }
        }

        return paquete;
    }

    /// <summary>Folio unico del pedido.</summary>
    public long Folio { get; }

    /// <summary>Cliente destinatario.</summary>
    public Cliente Cliente { get; }

    /// <summary>Fecha de registro (captura).</summary>
    public DateTime FechaRegistro { get; }

    /// <summary>La prioridad MAS URGENTE de sus paquetes (si alguno es Express, el pedido es Express).</summary>
    public Prioridad Prioridad { get; }

    /// <summary>Suma de los pesos de sus paquetes, en kg.</summary>
    public double PesoTotalKg { get; }

    /// <summary>Numero de paquetes.</summary>
    public int CantidadPaquetes => _paquetes.Contar;

    /// <summary>Estado actual en su ciclo de vida.</summary>
    public EstadoPedido Estado { get; private set; }

    /// <summary>Copia de los paquetes del pedido.</summary>
    /// <remarks>Tiempo O(k), espacio O(k).</remarks>
    /// <returns>Arreglo nuevo con los paquetes en el orden de captura.</returns>
    public Paquete[] Paquetes() => _paquetes.ACopiaArreglo();

    /// <summary>Cambia el estado si la transicion esta permitida por <see cref="TransicionesPedido"/>.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    /// <param name="nuevo">Estado destino.</param>
    /// <returns>El estado anterior (lo guarda la auditoria para poder deshacer).</returns>
    /// <exception cref="TransicionEstadoInvalidaException">Si la transicion no esta permitida (el estado no cambia).</exception>
    public EstadoPedido CambiarEstado(EstadoPedido nuevo)
    {
        if (!TransicionesPedido.EsValida(Estado, nuevo))
        {
            throw new TransicionEstadoInvalidaException(Folio, Estado, nuevo);
        }

        EstadoPedido anterior = Estado;
        Estado = nuevo;
        return anterior;
    }

    /// <summary>
    /// EXCLUSIVO DE LA AUDITORIA: restaura un estado anterior SALTANDOSE la matriz de transiciones. Deshacer una
    /// operacion es volver a un estado en el que el pedido YA estuvo, aunque esa "transicion de regreso" no exista
    /// en el flujo normal (p. ej. Cancelado -&gt; EnColaDespacho al deshacer una cancelacion). Es <c>internal</c>:
    /// solo lo ven Logistica.Servicios (Auditoria) y las pruebas (<c>InternalsVisibleTo</c>).
    /// </summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    /// <param name="estadoAnterior">Estado a restaurar.</param>
    /// <returns>El estado que tenia antes de restaurar.</returns>
    internal EstadoPedido CambiarEstadoPorReversion(EstadoPedido estadoAnterior)
    {
        EstadoPedido actual = Estado;
        Estado = Validar.Enumeracion(estadoAnterior, nameof(estadoAnterior));
        return actual;
    }

    /// <inheritdoc/>
    public override string ToString() =>
        $"Pedido {Folio} ({Prioridad}, {PesoTotalKg.ToString("0.##", CultureInfo.InvariantCulture)} kg, {CantidadPaquetes} paquete(s), {Estado})";
}
