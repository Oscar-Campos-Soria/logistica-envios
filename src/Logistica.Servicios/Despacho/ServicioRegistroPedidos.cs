using Logistica.Dominio.Entidades;
using Logistica.Estructuras.Excepciones;
using Logistica.Dominio.Enumeraciones;
using Logistica.Servicios.Catalogo;
using Logistica.Servicios.Clientes;
using Logistica.Servicios.Simulacion;

namespace Logistica.Servicios.Despacho;

/// <summary>
/// Caso de uso "registrar un pedido": da de alta sus paquetes en el catalogo de guias y lo recibe en el buffer del
/// despacho, de forma ATOMICA (o queda en los dos, o en ninguno).
/// </summary>
/// <remarks>Tiempo O(k log n) por pedido (k paquetes, n guias en el catalogo); espacio O(k).</remarks>
public sealed class ServicioRegistroPedidos
{
    /// <summary>Peso minimo de un paquete en el alta manual (kg).</summary>
    public const double PesoMinimoManualKg = 0.1;

    private readonly ServicioDespacho _despacho;
    private readonly ServicioCatalogo _catalogo;
    private readonly GeneradorDatos? _generador;
    private readonly ServicioClientes? _clientes;

    /// <summary>Crea el servicio.</summary>
    /// <param name="despacho">Despacho que recibe los pedidos.</param>
    /// <param name="catalogo">Catalogo donde se indexan las guias.</param>
    /// <exception cref="ArgumentNullException">Si algun argumento es <c>null</c>.</exception>
    public ServicioRegistroPedidos(ServicioDespacho despacho, ServicioCatalogo catalogo)
    {
        _despacho = despacho ?? throw new ArgumentNullException(nameof(despacho));
        _catalogo = catalogo ?? throw new ArgumentNullException(nameof(catalogo));
    }

    /// <summary>Crea el servicio con lo necesario para el alta manual (folios y guias del generador, clientes).</summary>
    /// <param name="despacho">Despacho que recibe los pedidos en su buffer.</param>
    /// <param name="catalogo">Catalogo donde se registran las guias.</param>
    /// <param name="generador">Generador que asigna folios y guias consecutivos.</param>
    /// <param name="clientes">Directorio de clientes.</param>
    /// <exception cref="ArgumentNullException">Si algun argumento es <c>null</c>.</exception>
    public ServicioRegistroPedidos(ServicioDespacho despacho, ServicioCatalogo catalogo, GeneradorDatos generador, ServicioClientes clientes)
        : this(despacho, catalogo)
    {
        _generador = generador ?? throw new ArgumentNullException(nameof(generador));
        _clientes = clientes ?? throw new ArgumentNullException(nameof(clientes));
    }

    /// <summary>Pedidos registrados con exito desde que se creo el servicio.</summary>
    public int PedidosRegistrados { get; private set; }

    /// <summary>Registra las guias del pedido en el catalogo y lo recibe en el buffer.</summary>
    /// <param name="pedido">Pedido en estado Registrado.</param>
    /// <exception cref="ArgumentNullException">Si el pedido es <c>null</c>.</exception>
    /// <exception cref="ClaveDuplicadaException">Si alguna guia ya existe en el catalogo (nada se modifica).</exception>
    /// <exception cref="DesbordamientoException">Si el buffer estatico esta lleno (las guias se retiran del catalogo).</exception>
    /// <exception cref="Dominio.Excepciones.ReglaDeNegocioException">Si el despacho rechaza el pedido (las guias se retiran).</exception>
    public void Registrar(Pedido pedido)
    {
        ArgumentNullException.ThrowIfNull(pedido);
        Paquete[] paquetes = pedido.Paquetes();
        foreach (Paquete paquete in paquetes)
        {
            if (_catalogo.IntentarObtenerPorGuia(paquete.NumeroGuia, out _))
            {
                throw new ClaveDuplicadaException($"La guia {paquete.NumeroGuia} ya esta registrada en el catalogo.");
            }
        }

        foreach (Paquete paquete in paquetes)
        {
            _catalogo.Registrar(paquete);
        }

        try
        {
            _despacho.RecibirPedido(pedido);
        }
        catch
        {
            foreach (Paquete paquete in paquetes)
            {
                _catalogo.Eliminar(paquete.NumeroGuia);
            }

            throw;
        }

        PedidosRegistrados++;
    }

    /// <summary>
    /// Alta manual de un pedido: valida todo ANTES de tocar nada, genera el folio y las guias con los consecutivos del
    /// generador y lo registra de forma atomica con <see cref="Registrar"/> (catalogo y buffer, o nada).
    /// </summary>
    /// <remarks>
    /// Tiempo O(k log n) por las k guias en el AVL del catalogo; espacio O(k). Si el buffer rechaza el pedido, los
    /// consecutivos ya asignados se pierden (quedan huecos en la numeracion, como en cualquier sistema de folios).
    /// </remarks>
    /// <param name="clienteId">Id del cliente.</param>
    /// <param name="paquetes">Paquetes con peso y prioridad (al menos uno).</param>
    /// <returns>El pedido registrado.</returns>
    /// <exception cref="ArgumentNullException">Si los paquetes son <c>null</c>.</exception>
    /// <exception cref="ArgumentException">Si no hay paquetes.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Si un peso esta fuera de 0.1 a 1000 kg o la prioridad no existe.</exception>
    /// <exception cref="ClaveNoEncontradaException">Si el cliente no existe.</exception>
    /// <exception cref="DesbordamientoException">Si el buffer estatico esta lleno (nada queda registrado).</exception>
    /// <exception cref="InvalidOperationException">Si el servicio se creo sin generador ni clientes.</exception>
    public Pedido RegistrarManual(int clienteId, PaqueteSolicitado[] paquetes)
    {
        if (_generador is null || _clientes is null)
        {
            throw new InvalidOperationException("El servicio se creo sin generador ni clientes: no admite altas manuales.");
        }

        ArgumentNullException.ThrowIfNull(paquetes);
        if (paquetes.Length == 0)
        {
            throw new ArgumentException("El pedido necesita al menos un paquete.", nameof(paquetes));
        }

        var pesos = new double[paquetes.Length];
        var prioridades = new Prioridad[paquetes.Length];
        for (int i = 0; i < paquetes.Length; i++)
        {
            (pesos[i], prioridades[i]) = Validado(paquetes[i], i);
        }

        Cliente cliente = _clientes.Obtener(clienteId);
        Pedido pedido = _generador.CrearPedido(cliente, pesos, prioridades);
        Registrar(pedido);
        return pedido;
    }

    private static (double PesoKg, Prioridad Prioridad) Validado(PaqueteSolicitado paquete, int indice)
    {
        if (!double.IsFinite(paquete.PesoKg) || paquete.PesoKg < PesoMinimoManualKg || paquete.PesoKg > Paquete.PesoMaximoKg)
        {
            throw new ArgumentOutOfRangeException(
                "pesoKg", paquete.PesoKg, $"El peso del paquete {indice + 1} debe estar entre 0.1 y 1000 kg.");
        }

        if (!Enum.IsDefined(paquete.Prioridad))
        {
            throw new ArgumentOutOfRangeException("prioridad", paquete.Prioridad, $"La prioridad del paquete {indice + 1} no existe (use Express o Estandar).");
        }

        return (paquete.PesoKg, paquete.Prioridad);
    }
}
