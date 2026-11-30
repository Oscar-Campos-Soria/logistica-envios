using Logistica.Dominio.Entidades;
using Logistica.Dominio.Enumeraciones;
using Logistica.Servicios.AsignacionCarga;
using Logistica.Servicios.Auditoria;
using Logistica.Servicios.Despacho;
using Logistica.Servicios.Ruteo;
using Logistica.Tests.Dominio;
using Xunit.Abstractions;

namespace Logistica.Tests.Servicios;

/// <summary>Flujo completo con la red de ejemplo: recepcion -> despacho priorizado -> asignacion -> ruteo -> deshacer.</summary>
public class IntegracionTests
{
    private readonly ITestOutputHelper _salida;

    public IntegracionTests(ITestOutputHelper salida)
    {
        _salida = salida;
    }

    [Fact]
    public void PuntaAPunta_30Pedidos_TresVehiculos_RecorridosYDeshacerUltimaAsignacion()
    {
        var reloj = new RelojFijo(Fabrica.FechaBase);
        RedLogistica red = RedEjemplo.Crear();
        var ruteo = new ServicioRuteo(red);
        var despacho = new ServicioDespacho(new BufferRecepcionEstatico<Pedido>(50), reloj);
        var auditoria = new ServicioAuditoria(reloj);
        Vehiculo[] flota = { new("CAM-300", 300, "ALM-01"), new("CAM-200", 200, "ALM-01"), new("VAN-150", 150, "ALM-01") };
        var asignacion = new ServicioAsignacionCarga(despacho, flota, auditoria);

        // 1) Recepcion de 30 pedidos mezclados; uno va al domicilio inaccesible DOM-12.
        var azar = new Random(20261129);
        var pedidos = new Pedido[30];
        for (int i = 0; i < pedidos.Length; i++)
        {
            int folio = i + 1;
            string domicilio = folio == 7 ? "DOM-12" : $"DOM-{(i % 11) + 1:D2}";
            var cliente = new Cliente(folio, $"Cliente {folio}", "25700", domicilio);
            Prioridad prioridad = azar.Next(3) == 0 ? Prioridad.Express : Prioridad.Estandar;
            var paquete = new Paquete($"GUIA-{folio:D6}", azar.Next(5, 61), "25700", prioridad, folio);
            pedidos[i] = new Pedido(folio, cliente, new[] { paquete }, reloj.Ahora);
            reloj.Avanzar(TimeSpan.FromMinutes(1));
            despacho.RecibirPedido(pedidos[i]);
        }

        Assert.Equal(30, despacho.PendientesEnBuffer);
        Assert.Equal(30, despacho.ProcesarRecepcion());
        Assert.All(pedidos, p => Assert.Equal(EstadoPedido.EnColaDespacho, p.Estado));

        // 2) Asignacion best-fit en orden de prioridad.
        ResultadoAsignacion resultado = asignacion.AsignarPendientes();
        _salida.WriteLine($"Asignados: {resultado.Asignaciones.Length}, rechazados: {resultado.Rechazados.Length}, motivo: {resultado.Motivo} ({resultado.DescripcionMotivo})");

        Assert.NotEmpty(resultado.Asignaciones);
        Assert.All(flota, v => Assert.True(v.CargaActualKg <= v.CapacidadKg + Vehiculo.ToleranciaKg));
        int expressAsignados = resultado.Asignaciones.Count(a => pedidos[a.Folio - 1].Prioridad == Prioridad.Express);
        int expressTotales = pedidos.Count(p => p.Prioridad == Prioridad.Express);
        if (resultado.Asignaciones.Length >= expressTotales)
        {
            Assert.Equal(expressTotales, expressAsignados); // ningun Estandar se asigno antes que un Express
        }

        for (int i = 1; i < resultado.Asignaciones.Length; i++)
        {
            Assert.True(ClavePrioridadDespacho.De(pedidos[resultado.Asignaciones[i - 1].Folio - 1]) < ClavePrioridadDespacho.De(pedidos[resultado.Asignaciones[i].Folio - 1]));
        }

        // 3) Recorrido de cada vehiculo desde su base por el vecino mas cercano.
        foreach (Vehiculo vehiculo in flota)
        {
            string[] destinos = vehiculo.Pedidos().Select(p => p.Cliente.NodoDomicilio).ToArray();
            RecorridoVehiculo recorrido = ruteo.PlanificarRecorrido(vehiculo.CodigoNodoBase, destinos);
            _salida.WriteLine($"--- {vehiculo} ---");
            _salida.WriteLine(recorrido.FormatearRecorrido());

            string[] distintos = destinos.Distinct().ToArray();
            Assert.Equal(distintos.Length, recorrido.Paradas.Length + recorrido.Inalcanzables.Length);
            Assert.Equal(distintos.Contains("DOM-12"), recorrido.Inalcanzables.Contains("DOM-12"));
            if (recorrido.Paradas.Length > 0)
            {
                Assert.True(recorrido.RegresaABase);
                Assert.Equal("ALM-01", recorrido.Tramos[0].Desde.Codigo);
                Assert.Equal("ALM-01", recorrido.Tramos[^1].Hacia.Codigo);
            }
        }

        // 4) Deshacer la ultima asignacion: el pedido vuelve al FRENTE de la cola y el vehiculo recupera capacidad.
        AsignacionPedido ultima = resultado.Asignaciones[^1];
        Pedido pedidoUltimo = pedidos[ultima.Folio - 1];
        Vehiculo vehiculoUltimo = flota.Single(v => v.Placa == ultima.Placa);
        double disponibleAntes = vehiculoUltimo.CapacidadDisponibleKg;
        int enColaAntes = despacho.PendientesEnCola;

        IOperacionRevertible deshecha = auditoria.Deshacer();

        Assert.IsType<OperacionAsignarAVehiculo>(deshecha);
        Assert.Equal(EstadoPedido.EnColaDespacho, pedidoUltimo.Estado);
        Assert.Same(pedidoUltimo, despacho.VerSiguiente());
        Assert.False(vehiculoUltimo.Contiene(ultima.Folio));
        Assert.Equal(disponibleAntes + pedidoUltimo.PesoTotalKg, vehiculoUltimo.CapacidadDisponibleKg, 9);
        Assert.Equal(enColaAntes + 1, despacho.PendientesEnCola);
        Assert.Equal(TipoRegistroAuditoria.Deshacer, auditoria.Bitacora()[^1].Tipo);
    }
}
