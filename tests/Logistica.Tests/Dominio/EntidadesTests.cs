using Logistica.Dominio.Entidades;
using Logistica.Dominio.Enumeraciones;
using Logistica.Dominio.Excepciones;

namespace Logistica.Tests.Dominio;

public class ClienteTests
{
    [Fact]
    public void Constructor_DatosValidos_GuardaYRecortaEspacios()
    {
        var cliente = new Cliente(7, "  Oscar Campos  ", "25700", " DOM-0007 ");

        Assert.Equal(7, cliente.Id);
        Assert.Equal("Oscar Campos", cliente.Nombre);
        Assert.Equal("25700", cliente.CodigoPostal);
        Assert.Equal("DOM-0007", cliente.NodoDomicilio);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void Constructor_IdNoPositivo_LanzaArgumentOutOfRange(int id)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Cliente(id, "A", "25700", "DOM-1"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_NombreVacio_LanzaArgumentException(string? nombre)
    {
        Assert.Throws<ArgumentException>(() => new Cliente(1, nombre!, "25700", "DOM-1"));
    }

    [Fact]
    public void Constructor_NombreDe100Caracteres_SeAceptaY101SeRechaza()
    {
        Assert.Equal(100, new Cliente(1, new string('a', 100), "25700", "DOM-1").Nombre.Length);
        Assert.Throws<ArgumentException>(() => new Cliente(1, new string('a', 101), "25700", "DOM-1"));
    }

    [Theory]
    [InlineData("2570")]    // 4 digitos
    [InlineData("257000")]  // 6 digitos
    [InlineData("25A00")]
    [InlineData(" 2570")]
    [InlineData("٢٥٧٠٠")]   // digitos arabigo-indicos: char.IsDigit los aceptaria
    [InlineData(null)]
    public void Constructor_CodigoPostalInvalido_LanzaArgumentException(string? cp)
    {
        Assert.Throws<ArgumentException>(() => new Cliente(1, "A", cp!, "DOM-1"));
    }

    [Fact]
    public void Constructor_NodoDomicilioVacio_LanzaArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new Cliente(1, "A", "25700", " "));
    }
}

public class PaqueteTests
{
    [Theory]
    [InlineData(0.001)]
    [InlineData(1000)] // borde superior incluido
    public void Constructor_PesoEnRango_SeAcepta(double peso)
    {
        Assert.Equal(peso, new Paquete("GUIA-000001", peso, "25700", Prioridad.Express, 1).PesoKg);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1000.01)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void Constructor_PesoFueraDeRango_LanzaArgumentOutOfRange(double peso)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Paquete("GUIA-000001", peso, "25700", Prioridad.Express, 1));
    }

    [Theory]
    [InlineData("GUIA-000001")]   // 6 digitos (minimo)
    [InlineData("GUIA-1234567890")] // 10 digitos (maximo)
    public void Constructor_GuiaValida_SeAcepta(string guia)
    {
        Assert.Equal(guia, new Paquete(guia, 1, "25700", Prioridad.Estandar, 1).NumeroGuia);
    }

    [Theory]
    [InlineData("GUIA-00001")]       // 5 digitos
    [InlineData("GUIA-12345678901")] // 11 digitos
    [InlineData("guia-000001")]      // prefijo en minusculas
    [InlineData("GUIA000001")]       // sin guion
    [InlineData("GUIA-00000A")]
    [InlineData("GUIA- 00001")]
    [InlineData("XGUIA-000001")]
    [InlineData("")]
    [InlineData(null)]
    public void Constructor_GuiaMalFormada_LanzaArgumentException(string? guia)
    {
        Assert.Throws<ArgumentException>(() => new Paquete(guia!, 1, "25700", Prioridad.Estandar, 1));
    }

    [Theory]
    [InlineData("2570")]
    [InlineData("257000")]
    public void Constructor_CodigoPostalInvalido_LanzaArgumentException(string cp)
    {
        Assert.Throws<ArgumentException>(() => new Paquete("GUIA-000001", 1, cp, Prioridad.Estandar, 1));
    }

    [Fact]
    public void Constructor_PrioridadNoDefinida_LanzaArgumentOutOfRange()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Paquete("GUIA-000001", 1, "25700", (Prioridad)9, 1));
    }

    [Fact]
    public void Constructor_ClienteIdNoPositivo_LanzaArgumentOutOfRange()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Paquete("GUIA-000001", 1, "25700", Prioridad.Estandar, 0));
    }

    [Fact]
    public void Prioridad_ExpressTieneMenorValorQueEstandar()
    {
        Assert.True(Prioridad.Express < Prioridad.Estandar);
        Assert.Equal(0, (int)Prioridad.Express);
    }
}

public class PedidoTests
{
    [Fact]
    public void Constructor_VariosPaquetes_CalculaPrioridadMasUrgenteYPesoTotal()
    {
        Cliente cliente = Fabrica.Cliente();
        var pedido = new Pedido(
            10,
            cliente,
            new[]
            {
                Fabrica.Paquete(1, 2.5, Prioridad.Estandar),
                Fabrica.Paquete(2, 4.0, Prioridad.Express),
                Fabrica.Paquete(3, 1.5, Prioridad.Estandar),
            },
            Fabrica.FechaBase);

        Assert.Equal(Prioridad.Express, pedido.Prioridad);
        Assert.Equal(8.0, pedido.PesoTotalKg);
        Assert.Equal(3, pedido.CantidadPaquetes);
        Assert.Equal(EstadoPedido.Registrado, pedido.Estado);
        Assert.Equal(Fabrica.FechaBase, pedido.FechaRegistro);
    }

    [Fact]
    public void Constructor_TodosEstandar_PrioridadEstandar()
    {
        Assert.Equal(Prioridad.Estandar, Fabrica.Pedido(1, Prioridad.Estandar).Prioridad);
    }

    [Fact]
    public void Paquetes_DevuelveCopiaQueNoAfectaAlPedido()
    {
        Pedido pedido = Fabrica.Pedido(1);

        Paquete[] copia = pedido.Paquetes();
        copia[0] = Fabrica.Paquete(99);

        Assert.Equal("GUIA-000001", pedido.Paquetes()[0].NumeroGuia);
    }

    [Fact]
    public void Constructor_ArregloDePaquetesModificadoDespues_NoAfectaAlPedido()
    {
        Paquete[] paquetes = { Fabrica.Paquete(1) };
        var pedido = new Pedido(1, Fabrica.Cliente(), paquetes, Fabrica.FechaBase);

        paquetes[0] = Fabrica.Paquete(2, 900);

        Assert.Equal(5, pedido.PesoTotalKg);
    }

    [Fact]
    public void Constructor_SinPaquetes_LanzaArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new Pedido(1, Fabrica.Cliente(), Array.Empty<Paquete>(), Fabrica.FechaBase));
    }

    [Fact]
    public void Constructor_GuiaRepetida_LanzaArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            new Pedido(1, Fabrica.Cliente(), new[] { Fabrica.Paquete(1), Fabrica.Paquete(1, 3) }, Fabrica.FechaBase));
    }

    [Fact]
    public void Constructor_PaqueteDeOtroCliente_LanzaArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            new Pedido(1, Fabrica.Cliente(1), new[] { Fabrica.Paquete(1, clienteId: 2) }, Fabrica.FechaBase));
    }

    [Fact]
    public void Constructor_ArgumentosInvalidos_LanzanExcepcionesDeArgumento()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Pedido(0, Fabrica.Cliente(), new[] { Fabrica.Paquete(1) }, Fabrica.FechaBase));
        Assert.Throws<ArgumentNullException>(() => new Pedido(1, null!, new[] { Fabrica.Paquete(1) }, Fabrica.FechaBase));
        Assert.Throws<ArgumentNullException>(() => new Pedido(1, Fabrica.Cliente(), null!, Fabrica.FechaBase));
        Assert.Throws<ArgumentNullException>(() => new Pedido(1, Fabrica.Cliente(), new Paquete[] { null! }, Fabrica.FechaBase));
        Assert.Throws<ArgumentException>(() => new Pedido(1, Fabrica.Cliente(), new[] { Fabrica.Paquete(1) }, default));
    }

    [Fact]
    public void CambiarEstado_TransicionValida_DevuelveElAnterior()
    {
        Pedido pedido = Fabrica.Pedido(1);

        EstadoPedido anterior = pedido.CambiarEstado(EstadoPedido.EnColaDespacho);

        Assert.Equal(EstadoPedido.Registrado, anterior);
        Assert.Equal(EstadoPedido.EnColaDespacho, pedido.Estado);
    }

    [Fact]
    public void CambiarEstado_TransicionInvalida_LanzaYNoCambiaElEstado()
    {
        Pedido pedido = Fabrica.Pedido(1);

        var ex = Assert.Throws<TransicionEstadoInvalidaException>(() => pedido.CambiarEstado(EstadoPedido.Entregado));

        Assert.Equal(EstadoPedido.Registrado, pedido.Estado);
        Assert.Equal(EstadoPedido.Registrado, ex.Desde);
        Assert.Equal(EstadoPedido.Entregado, ex.Hacia);
        Assert.Equal(1, ex.Folio);
        Assert.IsAssignableFrom<DominioException>(ex);
    }

    [Fact]
    public void CicloDeVidaCompleto_RegistradoHastaEntregado()
    {
        Pedido pedido = Fabrica.Pedido(1);
        foreach (EstadoPedido e in new[] { EstadoPedido.EnColaDespacho, EstadoPedido.Despachado, EstadoPedido.AsignadoAVehiculo, EstadoPedido.EnRuta, EstadoPedido.Entregado })
        {
            pedido.CambiarEstado(e);
        }

        Assert.Equal(EstadoPedido.Entregado, pedido.Estado);
    }

    [Fact]
    public void CambiarEstadoPorReversion_SeSaltaLaMatriz()
    {
        Pedido pedido = Fabrica.Pedido(1);
        pedido.CambiarEstado(EstadoPedido.Cancelado);

        EstadoPedido previo = pedido.CambiarEstadoPorReversion(EstadoPedido.Registrado); // Cancelado -> Registrado no existe en la matriz

        Assert.Equal(EstadoPedido.Cancelado, previo);
        Assert.Equal(EstadoPedido.Registrado, pedido.Estado);
    }
}

public class TransicionesPedidoTests
{
    /// <summary>Lista independiente (escrita a mano) de las transiciones permitidas: el oraculo de la matriz.</summary>
    private static readonly (EstadoPedido Desde, EstadoPedido Hacia)[] Permitidas =
    {
        (EstadoPedido.Registrado, EstadoPedido.EnColaDespacho),
        (EstadoPedido.Registrado, EstadoPedido.Cancelado),
        (EstadoPedido.EnColaDespacho, EstadoPedido.Despachado),
        (EstadoPedido.EnColaDespacho, EstadoPedido.Cancelado),
        (EstadoPedido.Despachado, EstadoPedido.AsignadoAVehiculo),
        (EstadoPedido.Despachado, EstadoPedido.EnColaDespacho),
        (EstadoPedido.AsignadoAVehiculo, EstadoPedido.EnRuta),
        (EstadoPedido.AsignadoAVehiculo, EstadoPedido.Despachado),
        (EstadoPedido.EnRuta, EstadoPedido.Entregado),
        (EstadoPedido.EnRuta, EstadoPedido.Despachado), // entrega fallida: regresa al almacen para reasignarse
    };

    /// <summary>Las 49 combinaciones (7 x 7) con el resultado esperado.</summary>
    public static TheoryData<EstadoPedido, EstadoPedido, bool> TodaLaMatriz
    {
        get
        {
            var datos = new TheoryData<EstadoPedido, EstadoPedido, bool>();
            foreach (EstadoPedido desde in Enum.GetValues<EstadoPedido>())
            {
                foreach (EstadoPedido hacia in Enum.GetValues<EstadoPedido>())
                {
                    datos.Add(desde, hacia, Permitidas.Contains((desde, hacia)));
                }
            }

            return datos;
        }
    }

    [Theory]
    [MemberData(nameof(TodaLaMatriz))]
    public void EsValida_CadaCombinacion_CoincideConLaEspecificacion(EstadoPedido desde, EstadoPedido hacia, bool esperado)
    {
        Assert.Equal(esperado, TransicionesPedido.EsValida(desde, hacia));
    }

    [Theory]
    [MemberData(nameof(TodaLaMatriz))]
    public void PedidoCambiarEstado_CadaCombinacion_AplicaORechazaSegunLaMatriz(EstadoPedido desde, EstadoPedido hacia, bool esperado)
    {
        Pedido pedido = Fabrica.Pedido(1);
        pedido.CambiarEstadoPorReversion(desde); // colocar el pedido en el estado de partida

        if (esperado)
        {
            Assert.Equal(desde, pedido.CambiarEstado(hacia));
            Assert.Equal(hacia, pedido.Estado);
        }
        else
        {
            Assert.Throws<TransicionEstadoInvalidaException>(() => pedido.CambiarEstado(hacia));
            Assert.Equal(desde, pedido.Estado);
        }
    }

    [Fact]
    public void Matriz_TieneExactamenteDiezTransiciones()
    {
        int total = 0;
        foreach (EstadoPedido desde in Enum.GetValues<EstadoPedido>())
        {
            total += TransicionesPedido.DestinosPermitidos(desde).Length;
        }

        Assert.Equal(10, total);
        Assert.Equal(7, TransicionesPedido.CantidadEstados);
    }

    [Theory]
    [InlineData(EstadoPedido.Entregado, true)]
    [InlineData(EstadoPedido.Cancelado, true)]
    [InlineData(EstadoPedido.Registrado, false)]
    [InlineData(EstadoPedido.EnRuta, false)]
    public void EsTerminal_SoloEntregadoYCancelado(EstadoPedido estado, bool terminal)
    {
        Assert.Equal(terminal, TransicionesPedido.EsTerminal(estado));
        Assert.Equal(terminal, TransicionesPedido.DestinosPermitidos(estado).Length == 0);
    }

    [Fact]
    public void DestinosPermitidos_Despachado_AsignarODevolverACola()
    {
        Assert.Equal(new[] { EstadoPedido.EnColaDespacho, EstadoPedido.AsignadoAVehiculo }, TransicionesPedido.DestinosPermitidos(EstadoPedido.Despachado));
    }

    [Fact]
    public void DestinosPermitidos_EnRuta_EntregarORegresarAlAlmacen()
    {
        Assert.Equal(new[] { EstadoPedido.Despachado, EstadoPedido.Entregado }, TransicionesPedido.DestinosPermitidos(EstadoPedido.EnRuta));
    }

    [Fact]
    public void EsValida_EstadoNoDefinido_LanzaArgumentOutOfRange()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => TransicionesPedido.EsValida((EstadoPedido)7, EstadoPedido.Registrado));
        Assert.Throws<ArgumentOutOfRangeException>(() => TransicionesPedido.EsValida(EstadoPedido.Registrado, (EstadoPedido)(-1)));
    }
}

public class RedVialTests
{
    [Fact]
    public void NodoDistribucion_DatosValidos_SeCrea()
    {
        var nodo = new NodoDistribucion("ALM-01", "Almacen Monclova", TipoNodo.AlmacenCentral, "25700");

        Assert.Equal("ALM-01", nodo.Codigo);
        Assert.Equal(TipoNodo.AlmacenCentral, nodo.Tipo);
    }

    [Fact]
    public void NodoDistribucion_DatosInvalidos_LanzanExcepcionesDeArgumento()
    {
        Assert.Throws<ArgumentException>(() => new NodoDistribucion("", "A", TipoNodo.Domicilio, "25700"));
        Assert.Throws<ArgumentException>(() => new NodoDistribucion("N", " ", TipoNodo.Domicilio, "25700"));
        Assert.Throws<ArgumentException>(() => new NodoDistribucion("N", "A", TipoNodo.Domicilio, "2570"));
        Assert.Throws<ArgumentOutOfRangeException>(() => new NodoDistribucion("N", "A", (TipoNodo)5, "25700"));
    }

    [Fact]
    public void ConexionVial_DatosValidos_SeCrea()
    {
        var conexion = new ConexionVial("ALM-01", "CA-02", 12.5, dobleSentido: true);

        Assert.Equal(12.5, conexion.DistanciaKm);
        Assert.True(conexion.DobleSentido);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void ConexionVial_DistanciaInvalida_LanzaArgumentOutOfRange(double km)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ConexionVial("A", "B", km, false));
    }

    [Fact]
    public void ConexionVial_OrigenIgualADestinoOCodigoVacio_LanzaArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new ConexionVial("A", "A", 1, false));
        Assert.Throws<ArgumentException>(() => new ConexionVial("", "B", 1, false));
    }
}

public class VehiculoTests
{
    [Fact]
    public void Cargar_HastaLaCapacidadExacta_SeAcepta()
    {
        var vehiculo = new Vehiculo("ABC-123", 100, "ALM-01");

        vehiculo.Cargar(Fabrica.Pedido(1, pesoKg: 60));
        vehiculo.Cargar(Fabrica.Pedido(2, pesoKg: 40));

        Assert.Equal(100, vehiculo.CargaActualKg);
        Assert.Equal(0, vehiculo.CapacidadDisponibleKg);
        Assert.Equal(2, vehiculo.CantidadPedidos);
    }

    [Fact]
    public void Cargar_DecimalesQueSumanLaCapacidad_NoSeRechazanPorRedondeo()
    {
        var vehiculo = new Vehiculo("ABC-123", 0.3, "ALM-01");

        vehiculo.Cargar(Fabrica.Pedido(1, pesoKg: 0.1));
        vehiculo.Cargar(Fabrica.Pedido(2, pesoKg: 0.2)); // 0.1 + 0.2 = 0.30000000000000004

        Assert.Equal(2, vehiculo.CantidadPedidos);
    }

    [Fact]
    public void Cargar_ExcedeLaCapacidad_LanzaReglaDeNegocioYNoCarga()
    {
        var vehiculo = new Vehiculo("ABC-123", 100, "ALM-01");
        vehiculo.Cargar(Fabrica.Pedido(1, pesoKg: 60));

        Assert.Throws<ReglaDeNegocioException>(() => vehiculo.Cargar(Fabrica.Pedido(2, pesoKg: 40.01)));

        Assert.Equal(60, vehiculo.CargaActualKg);
        Assert.Equal(1, vehiculo.CantidadPedidos);
    }

    [Fact]
    public void Cargar_MismoPedidoDosVeces_LanzaReglaDeNegocio()
    {
        var vehiculo = new Vehiculo("ABC-123", 100, "ALM-01");
        Pedido pedido = Fabrica.Pedido(1, pesoKg: 10);
        vehiculo.Cargar(pedido);

        Assert.Throws<ReglaDeNegocioException>(() => vehiculo.Cargar(pedido));
        Assert.Throws<ArgumentNullException>(() => vehiculo.Cargar(null!));
    }

    [Fact]
    public void Descargar_FolioCargado_LiberaCapacidad()
    {
        var vehiculo = new Vehiculo("ABC-123", 100, "ALM-01");
        vehiculo.Cargar(Fabrica.Pedido(1, pesoKg: 30));
        vehiculo.Cargar(Fabrica.Pedido(2, pesoKg: 50));

        Assert.True(vehiculo.Descargar(1));

        Assert.Equal(50, vehiculo.CargaActualKg);
        Assert.Equal(50, vehiculo.CapacidadDisponibleKg);
        Assert.Equal(new long[] { 2 }, vehiculo.Pedidos().Select(p => p.Folio).ToArray());
    }

    [Fact]
    public void Descargar_FolioNoCargado_DevuelveFalse()
    {
        var vehiculo = new Vehiculo("ABC-123", 100, "ALM-01");

        Assert.False(vehiculo.Descargar(99));
    }

    [Fact]
    public void ContieneYCabe_ReflejanLaCargaActual()
    {
        var vehiculo = new Vehiculo("ABC-123", 100, "ALM-01");
        vehiculo.Cargar(Fabrica.Pedido(1, pesoKg: 70));

        Assert.True(vehiculo.Contiene(1));
        Assert.False(vehiculo.Contiene(2));
        Assert.True(vehiculo.Cabe(30));     // exacto
        Assert.False(vehiculo.Cabe(30.01));
        vehiculo.Descargar(1);
        Assert.False(vehiculo.Contiene(1));
        Assert.True(vehiculo.Cabe(100));
    }

    [Fact]
    public void Pedidos_DevuelveCopia()
    {
        var vehiculo = new Vehiculo("ABC-123", 100, "ALM-01");
        vehiculo.Cargar(Fabrica.Pedido(1));

        vehiculo.Pedidos()[0] = Fabrica.Pedido(2);

        Assert.Equal(1, vehiculo.Pedidos()[0].Folio);
    }

    [Fact]
    public void Constructor_DatosInvalidos_LanzanExcepcionesDeArgumento()
    {
        Assert.Throws<ArgumentException>(() => new Vehiculo(" ", 100, "ALM-01"));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Vehiculo("A", 0, "ALM-01"));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Vehiculo("A", -1, "ALM-01"));
        Assert.Throws<ArgumentException>(() => new Vehiculo("A", 100, ""));
    }

    [Fact]
    public void Estado_VehiculoNuevo_EstaEnBase()
    {
        Assert.Equal(EstadoVehiculo.EnBase, new Vehiculo("ABC-123", 100, "ALM-01").Estado);
    }

    [Fact]
    public void IniciarRutaYRegresarABase_DesdeElEstadoCorrecto_CambianElEstado()
    {
        var vehiculo = new Vehiculo("ABC-123", 100, "ALM-01");

        vehiculo.IniciarRuta();
        Assert.Equal(EstadoVehiculo.EnRuta, vehiculo.Estado);

        vehiculo.RegresarABase();
        Assert.Equal(EstadoVehiculo.EnBase, vehiculo.Estado);
    }

    [Fact]
    public void IniciarRuta_YaEnRuta_LanzaReglaDeNegocio()
    {
        var vehiculo = new Vehiculo("ABC-123", 100, "ALM-01");
        vehiculo.IniciarRuta();

        Assert.Throws<ReglaDeNegocioException>(vehiculo.IniciarRuta);
        Assert.Equal(EstadoVehiculo.EnRuta, vehiculo.Estado);
    }

    [Fact]
    public void RegresarABase_YaEnBase_LanzaReglaDeNegocio()
    {
        var vehiculo = new Vehiculo("ABC-123", 100, "ALM-01");

        Assert.Throws<ReglaDeNegocioException>(vehiculo.RegresarABase);
        Assert.Equal(EstadoVehiculo.EnBase, vehiculo.Estado);
    }

    [Fact]
    public void Cargar_VehiculoEnRuta_LanzaReglaDeNegocioYNoCarga()
    {
        var vehiculo = new Vehiculo("ABC-123", 100, "ALM-01");
        vehiculo.IniciarRuta();

        Assert.Throws<ReglaDeNegocioException>(() => vehiculo.Cargar(Fabrica.Pedido(1, pesoKg: 10)));
        Assert.Equal(0, vehiculo.CantidadPedidos);
        Assert.Equal(0, vehiculo.CargaActualKg);
    }

    [Fact]
    public void CargarPorReversion_VehiculoEnRuta_VuelveACargar()
    {
        var vehiculo = new Vehiculo("ABC-123", 100, "ALM-01");
        vehiculo.IniciarRuta();

        vehiculo.CargarPorReversion(Fabrica.Pedido(1, pesoKg: 10));

        Assert.Equal(1, vehiculo.CantidadPedidos);
        Assert.Equal(10, vehiculo.CargaActualKg, 9);
    }
}

public class ClavePrioridadDespachoTests
{
    private static readonly DateTime T0 = Fabrica.FechaBase;

    [Fact]
    public void CompareTo_ExpressAntesQueEstandar_AunqueSeaMasNuevo()
    {
        var express = new ClavePrioridadDespacho(Prioridad.Express, T0.AddHours(5), 999);
        var estandar = new ClavePrioridadDespacho(Prioridad.Estandar, T0, 1);

        Assert.True(express.CompareTo(estandar) < 0);
        Assert.True(estandar.CompareTo(express) > 0);
        Assert.True(express < estandar);
    }

    [Fact]
    public void CompareTo_IgualPrioridad_ElMasAntiguoPrimero()
    {
        var antiguo = new ClavePrioridadDespacho(Prioridad.Estandar, T0, 50);
        var nuevo = new ClavePrioridadDespacho(Prioridad.Estandar, T0.AddMinutes(1), 10);

        Assert.True(antiguo < nuevo); // la fecha decide aunque el folio sea mayor
    }

    [Fact]
    public void CompareTo_IgualPrioridadYFecha_DesempataPorFolio()
    {
        var a = new ClavePrioridadDespacho(Prioridad.Express, T0, 7);
        var b = new ClavePrioridadDespacho(Prioridad.Express, T0, 8);

        Assert.True(a < b);
        Assert.True(b > a);
        Assert.True(a <= b && b >= a);
    }

    [Fact]
    public void CompareTo_ClavesIguales_Cero()
    {
        var a = new ClavePrioridadDespacho(Prioridad.Express, T0, 7);
        var copia = new ClavePrioridadDespacho(Prioridad.Express, T0, 7);

        Assert.Equal(0, a.CompareTo(copia));
        Assert.True(a <= copia && a >= copia);
        Assert.False(a < copia || a > copia);
    }

    [Fact]
    public void De_Pedido_TomaPrioridadFechaYFolio()
    {
        Pedido pedido = Fabrica.Pedido(42, Prioridad.Express);

        Assert.Equal(new ClavePrioridadDespacho(Prioridad.Express, pedido.FechaRegistro, 42), ClavePrioridadDespacho.De(pedido));
        Assert.Throws<ArgumentNullException>(() => ClavePrioridadDespacho.De(null!));
    }

    [Fact]
    public void OrdenTotal_100ClavesAleatorias_IgualQueOrdenarPorTresCriterios()
    {
        var azar = new Random(20261129);
        var claves = new ClavePrioridadDespacho[100];
        for (int i = 0; i < claves.Length; i++)
        {
            claves[i] = new ClavePrioridadDespacho((Prioridad)azar.Next(2), T0.AddMinutes(azar.Next(5)), azar.Next(1, 1000));
        }

        ClavePrioridadDespacho[] esperado = claves.OrderBy(c => (int)c.Prioridad).ThenBy(c => c.FechaRegistro).ThenBy(c => c.Folio).ToArray();
        ClavePrioridadDespacho[] ordenadas = (ClavePrioridadDespacho[])claves.Clone();
        Array.Sort(ordenadas); // usa CompareTo

        Assert.Equal(esperado, ordenadas);
    }
}
