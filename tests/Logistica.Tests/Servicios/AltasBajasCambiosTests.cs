using Logistica.Dominio.Entidades;
using Logistica.Dominio.Enumeraciones;
using Logistica.Dominio.Excepciones;
using Logistica.Estructuras.Excepciones;
using Logistica.Servicios.Auditoria;
using Logistica.Servicios.Composicion;
using Logistica.Servicios.Despacho;
using Logistica.Servicios.Flota;
using Logistica.Tests.Dominio;

namespace Logistica.Tests.Servicios;

/// <summary>Altas, consultas, cambios y bajas de clientes, vehiculos y pedidos (W3).</summary>
public class AltasBajasCambiosTests
{
    private static SistemaLogistica Sistema(int capacidadBuffer = 50) =>
        new(new BufferRecepcionEstatico<Pedido>(capacidadBuffer), SistemaLogistica.SemillaPorDefecto, new RelojFijo(Fabrica.FechaBase));

    private static PaqueteSolicitado[] Paquetes(params double[] pesos) => Array.ConvertAll(pesos, p => new PaqueteSolicitado(p, Prioridad.Estandar));

    // ---------------- Clientes ----------------

    [Fact]
    public void AgregarCliente_DomicilioDeLaRed_IdConsecutivoYCodigoPostalDelNodo()
    {
        SistemaLogistica s = Sistema();

        Cliente nuevo = s.Clientes.Agregar("  Ferreteria Lopez ", "DOM-05");

        Assert.Equal(SistemaLogistica.ClientesIniciales + 1, nuevo.Id);
        Assert.Equal(("Ferreteria Lopez", "DOM-05", s.Red.ObtenerNodo("DOM-05").CodigoPostal), (nuevo.Nombre, nuevo.NodoDomicilio, nuevo.CodigoPostal));
        Assert.Same(nuevo, s.Clientes.Obtener(nuevo.Id));
        Assert.Equal(nuevo.Id + 1, s.Clientes.Agregar("Otro", "DOM-12").Id); // DOM-12 se permite (la interfaz advierte)
    }

    [Fact]
    public void AgregarCliente_DomicilioInexistenteONoDomicilioONombreVacio_Lanza()
    {
        SistemaLogistica s = Sistema();

        Assert.Throws<ClaveNoEncontradaException>(() => s.Clientes.Agregar("A", "DOM-99"));
        Assert.Equal("domicilio", Assert.Throws<ArgumentException>(() => s.Clientes.Agregar("A", "ALM-01")).ParamName);
        Assert.Equal("nombre", Assert.Throws<ArgumentException>(() => s.Clientes.Agregar(" ", "DOM-01")).ParamName);
        Assert.Equal(SistemaLogistica.ClientesIniciales, s.Clientes.Contar);
    }

    [Fact]
    public void ActualizarCliente_CambiaNombreYDomicilio_LosPedidosRegistradosConservanElSuyo()
    {
        SistemaLogistica s = Sistema();
        Pedido previo = s.Registro.RegistrarManual(1, Paquetes(3));

        Cliente cambiado = s.Clientes.Actualizar(1, "Nombre nuevo", "DOM-09");

        Assert.Equal((1, "Nombre nuevo", "DOM-09"), (cambiado.Id, cambiado.Nombre, cambiado.NodoDomicilio));
        Assert.Same(cambiado, s.Clientes.Obtener(1));
        Assert.Equal(1, Array.FindIndex(s.Clientes.Todos(), c => c.Id == 1) + 1); // conserva su lugar en la lista
        Assert.Equal("DOM-01", previo.Cliente.NodoDomicilio);
        Assert.Throws<ClaveNoEncontradaException>(() => s.Clientes.Actualizar(999, "x", "DOM-01"));
    }

    [Fact]
    public void EliminarCliente_ConPedidoActivo_ReglaDeNegocio_YTerminadoOSinPedidos_SePermite()
    {
        SistemaLogistica s = Sistema();
        Cliente cliente = s.Clientes.Agregar("Con pedidos", "DOM-02");
        Pedido pedido = s.Registro.RegistrarManual(cliente.Id, Paquetes(2));

        Assert.Throws<ReglaDeNegocioException>(() => s.Clientes.Eliminar(cliente.Id)); // Registrado en el buffer
        s.Despacho.ProcesarRecepcion();
        Assert.Throws<ReglaDeNegocioException>(() => s.Clientes.Eliminar(cliente.Id)); // EnColaDespacho
        s.Auditoria.Ejecutar(new OperacionCancelarPedido(s.Despacho, pedido.Folio));
        s.Clientes.Eliminar(cliente.Id); // Cancelado es terminal

        Assert.False(s.Clientes.IntentarObtener(cliente.Id, out _));
        Assert.Throws<ClaveNoEncontradaException>(() => s.Clientes.Eliminar(cliente.Id));
    }

    [Fact]
    public void EliminarCliente_ConPedidoCargadoEnUnVehiculo_ReglaDeNegocio()
    {
        SistemaLogistica s = Sistema();
        Pedido pedido = s.Registro.RegistrarManual(3, Paquetes(1));
        s.Despacho.ProcesarRecepcion();
        s.Asignacion.AsignarPendientes();
        Assert.Equal(EstadoPedido.AsignadoAVehiculo, pedido.Estado);

        Assert.Throws<ReglaDeNegocioException>(() => s.Clientes.Eliminar(3));
    }

    // ---------------- Flota ----------------

    [Fact]
    public void AgregarVehiculo_RecibeCargaEnLaSiguienteAsignacion_YEliminadoYaNo()
    {
        SistemaLogistica s = Sistema();
        Vehiculo grande = s.Vehiculos.Agregar(" cam-900 ", 900, "ALM-02");
        s.Registro.RegistrarManual(1, Paquetes(600)); // solo cabe en el nuevo
        s.Despacho.ProcesarRecepcion();

        s.Asignacion.AsignarPendientes();

        Assert.Equal("CAM-900", grande.Placa);
        Assert.Equal(1, grande.CantidadPedidos);
        Assert.Contains(s.Flota, v => v.Placa == "CAM-900");
        Assert.Same(grande, s.Reparto.ObtenerVehiculo("CAM-900"));

        Vehiculo vacio = s.Vehiculos.Agregar("VAN-999", 999, "ALM-01");
        s.Vehiculos.Eliminar("VAN-999");
        s.Registro.RegistrarManual(1, Paquetes(950));
        s.Despacho.ProcesarRecepcion();
        Assert.Single(s.Asignacion.AsignarPendientes().Rechazados); // 950 kg: el eliminado ya no cuenta
        Assert.Equal(0, vacio.CantidadPedidos);
        Assert.Throws<ClaveNoEncontradaException>(() => s.Reparto.ObtenerVehiculo("VAN-999"));
    }

    [Fact]
    public void AgregarVehiculo_PlacaDuplicadaOInvalidaBaseNoAlmacenOCapacidadInvalida_Lanza()
    {
        SistemaLogistica s = Sistema();

        Assert.Throws<ClaveDuplicadaException>(() => s.Vehiculos.Agregar("van-150", 100, "ALM-01"));
        Assert.Equal("placa", Assert.Throws<ArgumentException>(() => s.Vehiculos.Agregar("ABC123", 100, "ALM-01")).ParamName);
        Assert.Equal("base", Assert.Throws<ArgumentException>(() => s.Vehiculos.Agregar("ABC-123", 100, "ACO-01")).ParamName);
        Assert.Throws<ClaveNoEncontradaException>(() => s.Vehiculos.Agregar("ABC-123", 100, "ALM-99"));
        Assert.Throws<ArgumentOutOfRangeException>(() => s.Vehiculos.Agregar("ABC-123", 0, "ALM-01"));
        Assert.Equal(3, s.Vehiculos.Contar);
    }

    [Fact]
    public void EliminarVehiculo_ConCargaOEnRuta_ReglaDeNegocio_EInexistente_ClaveNoEncontrada()
    {
        SistemaLogistica s = Sistema();
        s.Registro.RegistrarManual(1, Paquetes(10));
        s.Despacho.ProcesarRecepcion();
        string placa = s.Asignacion.AsignarPendientes().Asignaciones[0].Placa;

        Assert.Throws<ReglaDeNegocioException>(() => s.Vehiculos.Eliminar(placa)); // con carga
        s.Reparto.IniciarRuta(placa);
        Assert.Throws<ReglaDeNegocioException>(() => s.Vehiculos.Eliminar(placa)); // en ruta
        Assert.Throws<ClaveNoEncontradaException>(() => s.Vehiculos.Eliminar("ZZZ-000"));
        Assert.Equal(3, s.Vehiculos.Contar);
    }

    // ---------------- Pedidos ----------------

    [Fact]
    public void RegistrarManual_GuiasConsecutivasEnElCatalogoYPedidoEnElBuffer()
    {
        SistemaLogistica s = Sistema();

        Pedido pedido = s.Registro.RegistrarManual(4, new[] { new PaqueteSolicitado(2.5, Prioridad.Express), new PaqueteSolicitado(7, Prioridad.Estandar) });

        Assert.Equal((Prioridad.Express, EstadoPedido.Registrado, 9.5), (pedido.Prioridad, pedido.Estado, pedido.PesoTotalKg));
        Assert.Same(s.Clientes.Obtener(4), pedido.Cliente);
        Paquete[] paquetes = pedido.Paquetes();
        Assert.Equal(2, paquetes.Length);
        Assert.All(paquetes, p => Assert.Same(p, s.Catalogo.ObtenerPorGuia(p.NumeroGuia)));
        Assert.Equal(1, s.Despacho.PendientesEnBuffer);
    }

    [Fact]
    public void RegistrarManual_BufferEstaticoLleno_NiGuiasEnElCatalogoNiPedido()
    {
        SistemaLogistica s = Sistema(capacidadBuffer: 1);
        s.Registro.RegistrarManual(1, Paquetes(1));
        int guias = s.Catalogo.Contar;

        Assert.Throws<DesbordamientoException>(() => s.Registro.RegistrarManual(2, Paquetes(1, 2)));

        Assert.Equal(guias, s.Catalogo.Contar);
        Assert.Equal(1, s.Despacho.PendientesEnBuffer);
    }

    [Theory]
    [InlineData(0.09, "pesoKg")]
    [InlineData(1000.1, "pesoKg")]
    public void RegistrarManual_PesoFueraDeRango_ArgumentOutOfRangeSinTocarNada(double peso, string campo)
    {
        SistemaLogistica s = Sistema();

        Assert.Equal(campo, Assert.Throws<ArgumentOutOfRangeException>(() => s.Registro.RegistrarManual(1, Paquetes(5, peso))).ParamName);
        Assert.Equal(0, s.Catalogo.Contar);
    }

    [Fact]
    public void RegistrarManual_SinPaquetesClienteInexistenteOPrioridadInvalida_Lanza()
    {
        SistemaLogistica s = Sistema();

        Assert.Equal("paquetes", Assert.Throws<ArgumentException>(() => s.Registro.RegistrarManual(1, Array.Empty<PaqueteSolicitado>())).ParamName);
        Assert.Throws<ClaveNoEncontradaException>(() => s.Registro.RegistrarManual(999, Paquetes(1)));
        Assert.Equal("prioridad", Assert.Throws<ArgumentOutOfRangeException>(
            () => s.Registro.RegistrarManual(1, new[] { new PaqueteSolicitado(1, (Prioridad)7) })).ParamName);
        Assert.Equal(0, s.Catalogo.Contar);
    }

    [Fact]
    public void RegistrosDePedido_SoloLosQueLoMencionan_SinConfundirFolios()
    {
        SistemaLogistica s = Sistema();
        for (int i = 0; i < 12; i++)
        {
            s.Registro.RegistrarManual(1, Paquetes(1));
        }

        s.Despacho.ProcesarRecepcion();
        s.Auditoria.Ejecutar(new OperacionCancelarPedido(s.Despacho, 1));
        s.Auditoria.Ejecutar(new OperacionCancelarPedido(s.Despacho, 10));
        s.Auditoria.Deshacer();

        RegistroAuditoria[] historial = s.Auditoria.RegistrosDePedido(1);
        RegistroAuditoria[] historial10 = s.Auditoria.RegistrosDePedido(10);

        Assert.Equal(new[] { "Cancelar pedido 1" }, Array.ConvertAll(historial, r => r.Descripcion));
        Assert.Equal(new[] { TipoRegistroAuditoria.Ejecutar, TipoRegistroAuditoria.Deshacer }, Array.ConvertAll(historial10, r => r.Tipo));
        Assert.Empty(s.Auditoria.RegistrosDePedido(5));
    }

    [Fact]
    public void CompararBusquedas_GuiaExistenteEInexistente_PaqueteYTiemposMedidos()
    {
        SistemaLogistica s = Sistema();
        Pedido pedido = s.Registro.RegistrarManual(1, Paquetes(1, 2));
        string guia = pedido.Paquetes()[1].NumeroGuia;

        var encontrada = s.Catalogo.CompararBusquedas(guia);
        var ausente = s.Catalogo.CompararBusquedas("GUIA-999999");

        Assert.Same(pedido.Paquetes()[1], encontrada.Paquete);
        Assert.True(encontrada.MicrosegundosHash >= 0 && encontrada.MicrosegundosSecuencial >= 0);
        Assert.Null(ausente.Paquete);
        Assert.Null(ausente.MicrosegundosSecuencial);
        Assert.Throws<ArgumentNullException>(() => s.Catalogo.CompararBusquedas(null!));
    }
}
