using Logistica.Dominio.Entidades;
using Logistica.Dominio.Enumeraciones;
using Logistica.Estructuras.NoLineales;
using Logistica.Servicios.Auditoria;
using Logistica.Servicios.Despacho;
using Logistica.Web.Dtos;
using Logistica.Web.Sesion;

namespace Logistica.Web.Api;

/// <summary>Convierte el estado de los servicios en DTOs con arreglos (las estructuras propias nunca salen de C#).</summary>
public static class ConvertidorDtos
{
    private const int UltimasBitacora = 50;

    /// <summary>Pedido para la interfaz.</summary>
    /// <param name="p">Pedido.</param>
    /// <returns>El DTO.</returns>
    public static PedidoDto Pedido(Pedido p) =>
        new(p.Folio, p.Prioridad.ToString(), p.Estado.ToString(), p.PesoTotalKg, p.CantidadPaquetes, p.Cliente.Nombre, p.Cliente.NodoDomicilio, p.FechaRegistro);

    /// <summary>Varios pedidos.</summary>
    /// <param name="pedidos">Pedidos.</param>
    /// <returns>Arreglo nuevo.</returns>
    public static PedidoDto[] Pedidos(Pedido[] pedidos) => Array.ConvertAll(pedidos, Pedido);

    /// <summary>Arreglo del monticulo por posicion.</summary>
    /// <param name="entradas">Instantanea del monticulo.</param>
    /// <returns>Arreglo nuevo.</returns>
    public static EntradaMonticuloDto[] Monticulo(EntradaMonticulo<Pedido, ClavePrioridadDespacho>[] entradas)
    {
        var dtos = new EntradaMonticuloDto[entradas.Length];
        for (int i = 0; i < entradas.Length; i++)
        {
            Pedido p = entradas[i].Elemento;
            dtos[i] = new EntradaMonticuloDto(i, p.Folio, p.Prioridad.ToString(), p.Estado.ToString(), p.FechaRegistro);
        }

        return dtos;
    }

    /// <summary>Trazas del monticulo con sus estados por paso (los calcula C#; la interfaz solo los dibuja).</summary>
    /// <param name="trazas">Operaciones grabadas.</param>
    /// <returns>Arreglo nuevo.</returns>
    public static TrazaMonticuloDto[] Trazas(TrazaOperacionMonticulo<Pedido, ClavePrioridadDespacho>[] trazas)
    {
        var dtos = new TrazaMonticuloDto[trazas.Length];
        for (int t = 0; t < trazas.Length; t++)
        {
            TrazaOperacionMonticulo<Pedido, ClavePrioridadDespacho> traza = trazas[t];
            EntradaMonticulo<Pedido, ClavePrioridadDespacho>[][] estados = traza.Reproducir();
            long folio = traza.Operacion == OperacionMonticulo.Encolar ? traza.Antes[^1].Elemento.Folio : traza.Antes[0].Elemento.Folio;
            dtos[t] = new TrazaMonticuloDto(
                traza.Operacion.ToString(),
                folio,
                Array.ConvertAll(traza.Pasos, p => new PasoMonticuloDto(p.Operacion.ToString(), p.I, p.J, p.Tipo.ToString())),
                Array.ConvertAll(estados, Monticulo));
        }

        return dtos;
    }

    /// <summary>Estado de recepcion y despacho.</summary>
    /// <param name="estado">Sesion.</param>
    /// <returns>El DTO.</returns>
    public static DespachoDto Despacho(EstadoSesion estado)
    {
        ServicioDespacho despacho = estado.Sistema.Despacho;
        VistaBuffer<Pedido> vista = despacho.VistaBuffer();
        int? final = vista.Capacidad is int capacidad && vista.IndiceFrente is int frente ? (frente + vista.Elementos.Length) % capacidad : null;
        var buffer = new BufferDto(estado.TipoBuffer, vista.Capacidad, vista.IndiceFrente, final, Pedidos(vista.Elementos));
        return new DespachoDto(buffer, Monticulo(despacho.Monticulo()), Pedidos(despacho.PendientesDeCarga()), Pedidos(estado.Pedidos()));
    }

    /// <summary>Indicadores del tablero.</summary>
    /// <param name="estado">Sesion.</param>
    /// <returns>El DTO.</returns>
    public static DashboardDto Dashboard(EstadoSesion estado)
    {
        EstadoPedido[] estados = Enum.GetValues<EstadoPedido>();
        var conteos = new int[estados.Length];
        foreach (Pedido p in estado.Pedidos())
        {
            conteos[(int)p.Estado]++;
        }

        var porEstado = new ConteoEstadoDto[estados.Length];
        for (int i = 0; i < estados.Length; i++)
        {
            porEstado[i] = new ConteoEstadoDto(estados[i].ToString(), conteos[(int)estados[i]]);
        }

        var s = estado.Sistema;
        VehiculoDto[] flota = Array.ConvertAll(s.Flota, v => new VehiculoDto(v.Placa, v.CapacidadKg, v.CargaActualKg, v.CantidadPedidos, v.Estado.ToString()));
        return new DashboardDto(
            porEstado, s.Despacho.PendientesEnBuffer, s.Despacho.PendientesEnCola, s.Despacho.CantidadPendientesDeCarga,
            conteos[(int)EstadoPedido.Entregado], s.Reparto.CantidadEntregasFallidas, VehiculosEnRuta(s.Flota), flota, s.Auditoria.CantidadDeshacer, s.Auditoria.CantidadRehacer, Sesion(estado));
    }

    private static int VehiculosEnRuta(Vehiculo[] flota)
    {
        int enRuta = 0;
        foreach (Vehiculo v in flota)
        {
            enRuta += v.Estado == EstadoVehiculo.EnRuta ? 1 : 0;
        }

        return enRuta;
    }

    /// <summary>Pilas de la auditoria y las ultimas 50 entradas de la bitacora (la mas reciente primero).</summary>
    /// <param name="estado">Sesion.</param>
    /// <returns>El DTO.</returns>
    public static AuditoriaDto Auditoria(EstadoSesion estado)
    {
        ServicioAuditoria auditoria = estado.Sistema.Auditoria;
        RegistroAuditoria[] bitacora = auditoria.Bitacora();
        int cuantos = Math.Min(UltimasBitacora, bitacora.Length);
        var ultimas = new RegistroBitacoraDto[cuantos];
        for (int i = 0; i < cuantos; i++)
        {
            RegistroAuditoria r = bitacora[bitacora.Length - 1 - i];
            ultimas[i] = new RegistroBitacoraDto(r.Numero, r.Fecha, r.Tipo.ToString(), r.Descripcion);
        }

        return new AuditoriaDto(auditoria.OperacionesParaDeshacer(), auditoria.OperacionesParaRehacer(), ultimas, bitacora.Length);
    }

    /// <summary>Parametros de la sesion.</summary>
    /// <param name="estado">Sesion.</param>
    /// <returns>El DTO.</returns>
    public static SesionDto Sesion(EstadoSesion estado) => new(estado.Semilla, estado.TipoBuffer);
}
