using Logistica.Dominio.Entidades;
using Logistica.Dominio.Enumeraciones;
using Logistica.Estructuras.Lineales;
using Logistica.Servicios.Auditoria;
using Logistica.Servicios.Catalogo;
using Logistica.Servicios.Despacho;
using Logistica.Servicios.Ruteo;
using Logistica.Web.Dtos;
using Logistica.Web.Sesion;

namespace Logistica.Web.Api;

/// <summary>Conversiones y filtros de las paginas de altas, consultas, cambios y bajas (clientes, pedidos y guias).</summary>
public static class ConvertidorAbc
{
    /// <summary>Cliente con los datos de su domicilio y sus pedidos activos.</summary>
    /// <param name="estado">Sesion.</param>
    /// <param name="cliente">Cliente.</param>
    /// <returns>El DTO.</returns>
    public static ClienteDto Cliente(EstadoSesion estado, Cliente cliente)
    {
        ArgumentNullException.ThrowIfNull(estado);
        ArgumentNullException.ThrowIfNull(cliente);
        NodoDistribucion nodo = estado.Sistema.Red.ObtenerNodo(cliente.NodoDomicilio);
        return new ClienteDto(cliente.Id, cliente.Nombre, nodo.Codigo, nodo.Nombre, cliente.CodigoPostal,
            nodo.Codigo != RedEjemplo.DomicilioInaccesible, estado.Sistema.Clientes.PedidosActivos(cliente.Id));
    }

    /// <summary>Todos los clientes en orden de alta.</summary>
    /// <param name="estado">Sesion.</param>
    /// <returns>Arreglo nuevo.</returns>
    public static ClienteDto[] Clientes(EstadoSesion estado)
    {
        ArgumentNullException.ThrowIfNull(estado);
        return Array.ConvertAll(estado.Sistema.Clientes.Todos(), c => Cliente(estado, c));
    }

    /// <summary>Paquete con su guia.</summary>
    /// <param name="p">Paquete.</param>
    /// <returns>El DTO.</returns>
    public static PaqueteDto Paquete(Paquete p)
    {
        ArgumentNullException.ThrowIfNull(p);
        return new PaqueteDto(p.NumeroGuia, p.PesoKg, p.Prioridad.ToString(), p.CodigoPostal);
    }

    /// <summary>Detalle del pedido con su historial en la bitacora.</summary>
    /// <param name="estado">Sesion.</param>
    /// <param name="folio">Folio.</param>
    /// <returns>El DTO.</returns>
    public static PedidoDetalleDto Detalle(EstadoSesion estado, long folio)
    {
        ArgumentNullException.ThrowIfNull(estado);
        Pedido pedido = estado.Pedido(folio);
        NodoDistribucion destino = estado.Sistema.Red.ObtenerNodo(pedido.Cliente.NodoDomicilio);
        RegistroBitacoraDto[] historial = Array.ConvertAll(
            estado.Sistema.Auditoria.RegistrosDePedido(folio), r => new RegistroBitacoraDto(r.Numero, r.Fecha, r.Tipo.ToString(), r.Descripcion));
        return new PedidoDetalleDto(ConvertidorDtos.Pedido(pedido), pedido.Cliente.Id, destino.Codigo, destino.Nombre, Array.ConvertAll(pedido.Paquetes(), Paquete), historial);
    }

    /// <summary>Pedidos de la sesion filtrados (la mas reciente primero); los filtros vacios no filtran.</summary>
    /// <remarks>Tiempo O(p · k) con k = paquetes por pedido; espacio O(p).</remarks>
    /// <param name="estado">Sesion.</param>
    /// <param name="estadoPedido">Nombre de un EstadoPedido.</param>
    /// <param name="prioridad">Express o Estandar.</param>
    /// <param name="texto">Busca, sin distinguir mayusculas, en el folio, el nombre del cliente o las guias.</param>
    /// <returns>Arreglo nuevo.</returns>
    /// <exception cref="ArgumentException">Si el estado o la prioridad no existen.</exception>
    public static PedidoDto[] Filtrar(EstadoSesion estado, string? estadoPedido, string? prioridad, string? texto)
    {
        ArgumentNullException.ThrowIfNull(estado);
        EstadoPedido? porEstado = string.IsNullOrWhiteSpace(estadoPedido) ? null : Enumeracion<EstadoPedido>(estadoPedido, "estado");
        Prioridad? porPrioridad = string.IsNullOrWhiteSpace(prioridad) ? null : Enumeracion<Prioridad>(prioridad, "prioridad");
        string buscado = texto?.Trim() ?? string.Empty;
        Pedido[] todos = estado.Pedidos();
        var filtrados = new ArregloDinamico<PedidoDto>();
        for (int i = todos.Length - 1; i >= 0; i--)
        {
            Pedido p = todos[i];
            if ((porEstado is null || p.Estado == porEstado) && (porPrioridad is null || p.Prioridad == porPrioridad) && Coincide(p, buscado))
            {
                filtrados.Agregar(ConvertidorDtos.Pedido(p));
            }
        }

        return filtrados.ACopiaArreglo();
    }

    /// <summary>Busqueda de una guia con la tabla hash contra la secuencial (con calentamiento previo), y su pedido.</summary>
    /// <param name="estado">Sesion.</param>
    /// <param name="guia">Guia.</param>
    /// <returns>El DTO.</returns>
    public static BusquedaGuiaDto Guia(EstadoSesion estado, string guia)
    {
        ArgumentNullException.ThrowIfNull(estado);
        string buscada = (guia ?? string.Empty).Trim().ToUpperInvariant();
        ComparacionBusqueda c = estado.Sistema.Catalogo.CompararBusquedas(buscada);
        PedidoDto? pedido = estado.IntentarObtenerPorGuia(buscada, out Pedido? p) ? ConvertidorDtos.Pedido(p) : null;
        return new BusquedaGuiaDto(buscada, c.Paquete is not null, c.Paquete is null ? null : Paquete(c.Paquete), pedido,
            c.MicrosegundosHash, c.MicrosegundosSecuencial, estado.Sistema.Catalogo.Contar);
    }

    /// <summary>Paquetes del alta manual con su prioridad interpretada.</summary>
    /// <param name="paquetes">Paquetes de la solicitud.</param>
    /// <returns>Arreglo nuevo.</returns>
    /// <exception cref="ArgumentException">Si no hay paquetes o una prioridad no existe.</exception>
    public static PaqueteSolicitado[] Paquetes(SolicitudPaquete[]? paquetes)
    {
        if (paquetes is null || paquetes.Length == 0)
        {
            throw new ArgumentException("El pedido necesita al menos un paquete.", nameof(paquetes));
        }

        return Array.ConvertAll(paquetes, p => new PaqueteSolicitado(p.PesoKg, Enumeracion<Prioridad>(p.Prioridad, "prioridad")));
    }

    private static bool Coincide(Pedido p, string texto)
    {
        if (texto.Length == 0 || p.Folio.ToString(System.Globalization.CultureInfo.InvariantCulture) == texto
            || p.Cliente.Nombre.Contains(texto, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        foreach (Paquete paquete in p.Paquetes())
        {
            if (paquete.NumeroGuia.Contains(texto, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static T Enumeracion<T>(string? valor, string campo)
        where T : struct, Enum =>
        Enum.TryParse(valor?.Trim(), ignoreCase: true, out T resultado) && Enum.IsDefined(resultado) && !int.TryParse(valor, out _)
            ? resultado
            : throw new ArgumentException($"El valor '{valor}' no es valido para {campo}; use uno de: {string.Join(", ", Enum.GetNames<T>())}.", campo);
}
