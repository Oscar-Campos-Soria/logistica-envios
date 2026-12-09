using Logistica.Dominio.Entidades;
using Logistica.Dominio.Enumeraciones;
using Logistica.Servicios.AsignacionCarga;
using Logistica.Servicios.Auditoria;
using Logistica.Servicios.Despacho;
using Logistica.Tests.Dominio;

namespace Logistica.Tests.Servicios;

public class AsignacionCargaTests
{
    private readonly RelojFijo _reloj = new(Fabrica.FechaBase.AddDays(1));

    private (ServicioDespacho Despacho, ServicioAuditoria Auditoria) CrearCola(int capacidadHistorial, params Pedido[] pedidos)
    {
        var despacho = new ServicioDespacho(new BufferRecepcionDinamico<Pedido>(), _reloj);
        foreach (Pedido p in pedidos)
        {
            despacho.RecibirPedido(p);
        }

        despacho.ProcesarRecepcion();
        return (despacho, new ServicioAuditoria(_reloj, capacidadHistorial));
    }

    private (ServicioDespacho Despacho, ServicioAuditoria Auditoria) CrearCola(params Pedido[] pedidos) => CrearCola(500, pedidos);

    private static Vehiculo V(string placa, double capacidad) => new(placa, capacidad, "ALM-01");

    [Fact]
    public void BestFit_EligeElVehiculoMasAjustadoDondeCabe()
    {
        // Flota en orden Grande, Mediano, Chico: first-fit tomaria siempre el Grande.
        Vehiculo grande = V("GRANDE", 100);
        Vehiculo mediano = V("MEDIANO", 50);
        Vehiculo chico = V("CHICO", 30);
        (ServicioDespacho despacho, ServicioAuditoria auditoria) = CrearCola(
            Fabrica.Pedido(1, pesoKg: 25),
            Fabrica.Pedido(2, pesoKg: 40),
            Fabrica.Pedido(3, pesoKg: 90));
        var servicio = new ServicioAsignacionCarga(despacho, new[] { grande, mediano, chico }, auditoria);

        ResultadoAsignacion resultado = servicio.AsignarPendientes();

        Assert.Equal(new[] { "CHICO", "MEDIANO", "GRANDE" }, resultado.Asignaciones.Select(a => a.Placa).ToArray());
        Assert.Equal(MotivoDetencion.ColaVacia, resultado.Motivo); // con first-fit el de 90 kg ya no cabria
        Assert.Null(resultado.FolioDetenido);
        Assert.Equal(5, chico.CapacidadDisponibleKg);
        Assert.Equal(10, mediano.CapacidadDisponibleKg);
        Assert.Equal(10, grande.CapacidadDisponibleKg);
    }

    [Fact]
    public void BestFit_VehiculoEnRuta_SeIgnoraAunqueSeaElMasAjustado()
    {
        Vehiculo enRuta = V("EN-RUTA", 60); // el mas ajustado para 50 kg, pero esta repartiendo
        Vehiculo enBase = V("EN-BASE", 200);
        enRuta.IniciarRuta();
        (ServicioDespacho despacho, ServicioAuditoria auditoria) = CrearCola(Fabrica.Pedido(1, pesoKg: 50));

        ResultadoAsignacion resultado = new ServicioAsignacionCarga(despacho, new[] { enRuta, enBase }, auditoria).AsignarPendientes();

        Assert.Equal(new[] { "EN-BASE" }, resultado.Asignaciones.Select(a => a.Placa).ToArray());
        Assert.Equal(MotivoDetencion.ColaVacia, resultado.Motivo);
        Assert.Equal(0, enRuta.CantidadPedidos);
    }

    [Fact]
    public void AsignarPendientes_TodaLaFlotaEnRuta_SeDetieneSinAsignarNiPerderElPedido()
    {
        Vehiculo unico = V("UNICO", 100);
        unico.IniciarRuta();
        (ServicioDespacho despacho, ServicioAuditoria auditoria) = CrearCola(Fabrica.Pedido(1, pesoKg: 10));

        ResultadoAsignacion resultado = new ServicioAsignacionCarga(despacho, new[] { unico }, auditoria).AsignarPendientes();

        Assert.Empty(resultado.Asignaciones);
        Assert.Equal(MotivoDetencion.NoCabeEnNingunVehiculo, resultado.Motivo);
        Assert.Equal(1, resultado.FolioDetenido);
        Assert.Equal(EstadoPedido.EnColaDespacho, despacho.VerSiguiente().Estado);
        Assert.Equal(0, auditoria.CantidadDeshacer);
    }

    [Fact]
    public void OperacionAsignar_VehiculoEnRuta_LanzaSinTocarElDespacho()
    {
        Vehiculo enRuta = V("EN-RUTA", 100);
        enRuta.IniciarRuta();
        Pedido pedido = Fabrica.Pedido(1, pesoKg: 10);
        (ServicioDespacho despacho, _) = CrearCola(pedido);

        Assert.Throws<Logistica.Dominio.Excepciones.ReglaDeNegocioException>(() => new OperacionAsignarAVehiculo(despacho, enRuta, pedido).Ejecutar());

        Assert.Null(despacho.FechaUltimoDespacho); // ni siquiera se saco de la cola
        Assert.Same(pedido, despacho.VerSiguiente());
        Assert.Equal(EstadoPedido.EnColaDespacho, pedido.Estado);
    }

    [Fact]
    public void BestFit_EmpateDeCapacidadDisponible_GanaElPrimeroDeLaFlota()
    {
        Vehiculo a = V("A", 40);
        Vehiculo b = V("B", 40);
        (ServicioDespacho despacho, ServicioAuditoria auditoria) = CrearCola(Fabrica.Pedido(1, pesoKg: 10));

        ResultadoAsignacion resultado = new ServicioAsignacionCarga(despacho, new[] { a, b }, auditoria).AsignarPendientes();

        Assert.Equal("A", resultado.Asignaciones[0].Placa);
    }

    [Fact]
    public void Asignar_CambiaEstadosYCargaLosVehiculosEnOrdenDePrioridad()
    {
        Pedido normal = Fabrica.Pedido(1, Prioridad.Estandar, 10);
        Pedido urgente = Fabrica.Pedido(2, Prioridad.Express, 10);
        Vehiculo vehiculo = V("A", 100);
        (ServicioDespacho despacho, ServicioAuditoria auditoria) = CrearCola(normal, urgente);

        ResultadoAsignacion resultado = new ServicioAsignacionCarga(despacho, new[] { vehiculo }, auditoria).AsignarPendientes();

        Assert.Equal(new long[] { 2, 1 }, resultado.Asignaciones.Select(a => a.Folio).ToArray());
        Assert.Equal(EstadoPedido.AsignadoAVehiculo, normal.Estado);
        Assert.Equal(EstadoPedido.AsignadoAVehiculo, urgente.Estado);
        Assert.Equal(new long[] { 2, 1 }, vehiculo.Pedidos().Select(p => p.Folio).ToArray());
        Assert.Equal(2, auditoria.CantidadDeshacer);
    }

    [Fact]
    public void NoAdelantar_ExpressQueNoCabeAhora_DetieneYNoDejaPasarAlEstandar()
    {
        Vehiculo vehiculo = V("A", 50);
        vehiculo.Cargar(Fabrica.Pedido(900, pesoKg: 30)); // carga previa: quedan 20 kg
        Pedido expressPesado = Fabrica.Pedido(1, Prioridad.Express, 30);
        Pedido estandarLigero = Fabrica.Pedido(2, Prioridad.Estandar, 10);
        (ServicioDespacho despacho, ServicioAuditoria auditoria) = CrearCola(expressPesado, estandarLigero);

        ResultadoAsignacion resultado = new ServicioAsignacionCarga(despacho, new[] { vehiculo }, auditoria).AsignarPendientes();

        Assert.Empty(resultado.Asignaciones);
        Assert.Empty(resultado.Rechazados);
        Assert.Equal(MotivoDetencion.NoCabeEnNingunVehiculo, resultado.Motivo);
        Assert.Equal(1, resultado.FolioDetenido);
        Assert.Same(expressPesado, despacho.VerSiguiente()); // sigue al frente
        Assert.Equal(EstadoPedido.EnColaDespacho, estandarLigero.Estado); // el ligero no lo adelanto
        Assert.Equal(20, vehiculo.CapacidadDisponibleKg);
    }

    [Fact]
    public void NoCabeAhoraPeroSiDespues_TrasDescargarSeAsignaEnOrden()
    {
        Vehiculo vehiculo = V("A", 50);
        vehiculo.Cargar(Fabrica.Pedido(900, pesoKg: 30));
        Pedido expressPesado = Fabrica.Pedido(1, Prioridad.Express, 30);
        Pedido estandarLigero = Fabrica.Pedido(2, Prioridad.Estandar, 10);
        (ServicioDespacho despacho, ServicioAuditoria auditoria) = CrearCola(expressPesado, estandarLigero);
        var servicio = new ServicioAsignacionCarga(despacho, new[] { vehiculo }, auditoria);
        Assert.Equal(MotivoDetencion.NoCabeEnNingunVehiculo, servicio.AsignarPendientes().Motivo);

        vehiculo.Descargar(900); // el vehiculo entrego su carga anterior

        ResultadoAsignacion segunda = servicio.AsignarPendientes();
        Assert.Equal(new long[] { 1, 2 }, segunda.Asignaciones.Select(a => a.Folio).ToArray());
        Assert.Equal(MotivoDetencion.ColaVacia, segunda.Motivo);
    }

    [Fact]
    public void PedidoMasPesadoQueTodaLaFlota_SeRechazaYSeContinua()
    {
        Pedido gigante = Fabrica.Pedido(1, Prioridad.Express, 150);
        Pedido normal = Fabrica.Pedido(2, Prioridad.Estandar, 20);
        (ServicioDespacho despacho, ServicioAuditoria auditoria) = CrearCola(gigante, normal);
        var servicio = new ServicioAsignacionCarga(despacho, new[] { V("A", 100), V("B", 60) }, auditoria);

        ResultadoAsignacion resultado = servicio.AsignarPendientes();

        PedidoRechazado rechazo = Assert.Single(resultado.Rechazados);
        Assert.Equal(1, rechazo.Folio);
        Assert.Contains("nunca cabra", rechazo.Motivo);
        Assert.Equal(EstadoPedido.Cancelado, gigante.Estado);
        Assert.Equal(new long[] { 2 }, resultado.Asignaciones.Select(a => a.Folio).ToArray());
        Assert.Equal(MotivoDetencion.ColaVacia, resultado.Motivo);
        Assert.Equal(100, servicio.CapacidadMaximaFlotaKg);

        // El rechazo tambien es revertible: deshacer asignacion y luego el rechazo.
        auditoria.Deshacer();
        auditoria.Deshacer();
        Assert.Same(gigante, despacho.VerSiguiente());
        Assert.Equal(EstadoPedido.EnColaDespacho, gigante.Estado);
    }

    [Fact]
    public void PedidoDelTamanoExactoDelVehiculoMasGrande_NoSeRechaza()
    {
        (ServicioDespacho despacho, ServicioAuditoria auditoria) = CrearCola(Fabrica.Pedido(1, pesoKg: 100));

        ResultadoAsignacion resultado = new ServicioAsignacionCarga(despacho, new[] { V("A", 100) }, auditoria).AsignarPendientes();

        Assert.Empty(resultado.Rechazados);
        Assert.Single(resultado.Asignaciones);
    }

    [Fact]
    public void FlotaVacia_SeDetieneSinTocarLaCola()
    {
        Pedido pedido = Fabrica.Pedido(1);
        (ServicioDespacho despacho, ServicioAuditoria auditoria) = CrearCola(pedido);

        ResultadoAsignacion resultado = new ServicioAsignacionCarga(despacho, Array.Empty<Vehiculo>(), auditoria).AsignarPendientes();

        Assert.Equal(MotivoDetencion.SinVehiculos, resultado.Motivo);
        Assert.Equal(1, resultado.FolioDetenido);
        Assert.Equal(EstadoPedido.EnColaDespacho, pedido.Estado);
        Assert.False(auditoria.PuedeDeshacer);
    }

    [Fact]
    public void ColaVacia_SinAsignaciones()
    {
        (ServicioDespacho despacho, ServicioAuditoria auditoria) = CrearCola();

        ResultadoAsignacion resultado = new ServicioAsignacionCarga(despacho, new[] { V("A", 10) }, auditoria).AsignarPendientes();

        Assert.Equal(MotivoDetencion.ColaVacia, resultado.Motivo);
        Assert.Empty(resultado.Asignaciones);
    }

    [Fact]
    public void DeshacerAsignacion_PedidoVuelveAlFrenteYElVehiculoRecuperaCapacidad()
    {
        Pedido urgente = Fabrica.Pedido(1, Prioridad.Express, 30);
        Pedido normal = Fabrica.Pedido(2, Prioridad.Estandar, 30);
        Vehiculo vehiculo = V("A", 100);
        (ServicioDespacho despacho, ServicioAuditoria auditoria) = CrearCola(urgente, normal);
        new ServicioAsignacionCarga(despacho, new[] { vehiculo }, auditoria).AsignarPendientes();

        auditoria.Deshacer(); // deshace la del normal
        auditoria.Deshacer(); // deshace la del urgente

        Assert.Same(urgente, despacho.VerSiguiente());
        Assert.Equal(EstadoPedido.EnColaDespacho, urgente.Estado);
        Assert.Equal(EstadoPedido.EnColaDespacho, normal.Estado);
        Assert.Equal(100, vehiculo.CapacidadDisponibleKg);
        Assert.Equal(0, vehiculo.CantidadPedidos);

        auditoria.Rehacer(); // rehace la del urgente
        Assert.True(vehiculo.Contiene(1));
        Assert.Same(normal, despacho.VerSiguiente());
    }

    [Fact]
    public void HistorialLleno_SeDetieneYElPedidoQuedaEnLaCola()
    {
        Pedido segundo = Fabrica.Pedido(2, pesoKg: 5);
        (ServicioDespacho despacho, ServicioAuditoria auditoria) = CrearCola(1, Fabrica.Pedido(1, pesoKg: 5), segundo);

        ResultadoAsignacion resultado = new ServicioAsignacionCarga(despacho, new[] { V("A", 100) }, auditoria).AsignarPendientes();

        Assert.Single(resultado.Asignaciones);
        Assert.Equal(MotivoDetencion.HistorialAuditoriaLleno, resultado.Motivo);
        Assert.Equal(2, resultado.FolioDetenido);
        Assert.Same(segundo, despacho.VerSiguiente());
    }

    [Fact]
    public void Constructor_ArgumentosInvalidos_Lanzan()
    {
        (ServicioDespacho despacho, ServicioAuditoria auditoria) = CrearCola();

        Assert.Throws<ArgumentException>(() => new ServicioAsignacionCarga(despacho, new[] { V("A", 1), V("A", 2) }, auditoria));
        Assert.Throws<ArgumentNullException>(() => new ServicioAsignacionCarga(despacho, new Vehiculo[] { null! }, auditoria));
        Assert.Throws<ArgumentNullException>(() => new ServicioAsignacionCarga(null!, Array.Empty<Vehiculo>(), auditoria));
        Assert.Throws<ArgumentNullException>(() => new ServicioAsignacionCarga(despacho, (Vehiculo[])null!, auditoria));
        Assert.Throws<ArgumentNullException>(() => new ServicioAsignacionCarga(despacho, (Logistica.Servicios.Flota.ServicioFlota)null!, auditoria));
        Assert.Throws<ArgumentNullException>(() => new ServicioAsignacionCarga(despacho, Array.Empty<Vehiculo>(), null!));
    }

    [Fact]
    public void Flota_DevuelveCopia()
    {
        (ServicioDespacho despacho, ServicioAuditoria auditoria) = CrearCola();
        var servicio = new ServicioAsignacionCarga(despacho, new[] { V("A", 1) }, auditoria);

        servicio.Flota()[0] = V("B", 2);

        Assert.Equal("A", servicio.Flota()[0].Placa);
    }

    [Fact]
    public void Propiedad_200PedidosAleatorios_InvariantesDeLaAsignacion()
    {
        var azar = new Random(20261129);
        var pedidos = new Pedido[200];
        for (int i = 0; i < pedidos.Length; i++)
        {
            pedidos[i] = Fabrica.Pedido(i + 1, (Prioridad)azar.Next(2), azar.Next(1, 120), Fabrica.FechaBase.AddMinutes(azar.Next(30)));
        }

        Vehiculo[] flota = { V("V1", 300), V("V2", 250), V("V3", 200), V("V4", 150), V("V5", 100) };
        (ServicioDespacho despacho, ServicioAuditoria auditoria) = CrearCola(pedidos);
        var servicio = new ServicioAsignacionCarga(despacho, flota, auditoria);

        ResultadoAsignacion resultado = servicio.AsignarPendientes();

        // 1) Ningun vehiculo excede su capacidad y cada asignacion esta en su vehiculo.
        foreach (Vehiculo v in flota)
        {
            Assert.True(v.CargaActualKg <= v.CapacidadKg + Vehiculo.ToleranciaKg);
        }

        foreach (AsignacionPedido a in resultado.Asignaciones)
        {
            Assert.True(flota.Single(v => v.Placa == a.Placa).Contiene(a.Folio));
        }

        // 2) Las asignaciones salen en el orden de la clave de prioridad (nadie adelanto a nadie).
        ClavePrioridadDespacho[] claves = resultado.Asignaciones
            .Select(a => ClavePrioridadDespacho.De(pedidos[a.Folio - 1]))
            .ToArray();
        for (int i = 1; i < claves.Length; i++)
        {
            Assert.True(claves[i - 1] < claves[i]);
        }

        // 3) Si se detuvo, el pedido del frente realmente no cabe en ningun vehiculo.
        if (resultado.Motivo == MotivoDetencion.NoCabeEnNingunVehiculo)
        {
            Pedido frente = despacho.VerSiguiente();
            Assert.Equal(resultado.FolioDetenido, frente.Folio);
            Assert.All(flota, v => Assert.False(v.Cabe(frente.PesoTotalKg)));
        }

        Assert.True(resultado.Asignaciones.Length > 0);
    }
}
