using Logistica.Dominio.Entidades;
using Logistica.Estructuras.Excepciones;
using Logistica.Servicios.Catalogo;

namespace Logistica.Servicios.Despacho;

/// <summary>
/// Caso de uso "registrar un pedido": da de alta sus paquetes en el catalogo de guias y lo recibe en el buffer del
/// despacho, de forma ATOMICA (o queda en los dos, o en ninguno).
/// </summary>
/// <remarks>Tiempo O(k log n) por pedido (k paquetes, n guias en el catalogo); espacio O(k).</remarks>
public sealed class ServicioRegistroPedidos
{
    private readonly ServicioDespacho _despacho;
    private readonly ServicioCatalogo _catalogo;

    /// <summary>Crea el servicio.</summary>
    /// <param name="despacho">Despacho que recibe los pedidos.</param>
    /// <param name="catalogo">Catalogo donde se indexan las guias.</param>
    /// <exception cref="ArgumentNullException">Si algun argumento es <c>null</c>.</exception>
    public ServicioRegistroPedidos(ServicioDespacho despacho, ServicioCatalogo catalogo)
    {
        _despacho = despacho ?? throw new ArgumentNullException(nameof(despacho));
        _catalogo = catalogo ?? throw new ArgumentNullException(nameof(catalogo));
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
}
