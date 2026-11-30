using Logistica.Consola;
using Logistica.Consola.EntradaSalida;
using Logistica.Consola.Menus;
using Logistica.Dominio.Entidades;
using Logistica.Dominio.Enumeraciones;
using Logistica.Tests.Dominio;
using Logistica.Tests.Servicios;

namespace Logistica.Tests.Consola;

/// <summary>Un guion por menu con la consola falsa: se verifican textos clave de la salida.</summary>
public class MenusTests
{
    private static ContextoAplicacion Contexto(TipoBuffer tipo = TipoBuffer.Dinamico) =>
        new(tipo, ContextoAplicacion.SemillaPorDefecto, new RelojFijo(Fabrica.FechaBase));

    private static void Registrar(ContextoAplicacion contexto, int n)
    {
        foreach (Pedido pedido in contexto.Generador.GenerarPedidos(n, contexto.Clientes.Todos()))
        {
            contexto.Registro.Registrar(pedido);
        }
    }

    private static ConsolaFalsa Correr(Func<ContextoAplicacion, IConsola, LectorEntrada, IMenu> crear, ContextoAplicacion contexto, params string[] entradas)
    {
        var consola = new ConsolaFalsa(entradas);
        crear(contexto, consola, new LectorEntrada(consola)).Ejecutar();
        Assert.Equal(0, consola.EntradasRestantes); // el guion se consumio completo y el menu termino con "0"
        return consola;
    }

    [Fact]
    public void Recepcion_GenerarProcesarDespacharYEstado()
    {
        ContextoAplicacion contexto = Contexto();

        ConsolaFalsa consola = Correr((c, k, l) => new MenuRecepcionDespacho(c, k, l), contexto, "2", "10", "3", "4", "5", "7", "0");

        Assert.Contains("10 pedido(s) registrados en el buffer.", consola.Salida);
        Assert.Contains("10 pedido(s) procesados", consola.Salida);
        Assert.Contains("Siguiente: Folio", consola.Salida);
        Assert.Contains("Despachado: Folio", consola.Salida);
        Assert.Contains("Pendientes en cola:   9", consola.Salida);
        Assert.Contains("dinamico (ColaEnlazada", consola.Salida);
        Assert.Empty(consola.Errores);
        Assert.Equal(1, contexto.Auditoria.CantidadDeshacer); // el despacho quedo en la auditoria
    }

    [Fact]
    public void Recepcion_RegistroManualConValidaciones()
    {
        ContextoAplicacion contexto = Contexto();

        // cliente 999 no existe -> error controlado; luego cliente 1 con 2 paquetes (peso con coma) -> registrado
        ConsolaFalsa consola = Correr(
            (c, k, l) => new MenuRecepcionDespacho(c, k, l),
            contexto,
            "1", "999",
            "1", "1", "2", "12.5", "1", "3,5", "2",
            "7", "0");

        Assert.Contains("[ClaveNoEncontradaException] No existe el cliente 999.", consola.Salida);
        Assert.Contains("Registrado en el buffer: Folio", consola.Salida);
        Assert.Contains("Express", consola.Salida);
        Assert.Contains("16 kg", consola.Salida);
        Assert.Contains("Pendientes en buffer: 1", consola.Salida);
        Assert.Single(consola.Errores);
        Assert.Equal(2, contexto.Catalogo.Contar);
    }

    [Fact]
    public void Recepcion_ErroresControlados_ColaVaciaYFolioInexistente_NoTumbanElMenu()
    {
        ConsolaFalsa consola = Correr((c, k, l) => new MenuRecepcionDespacho(c, k, l), Contexto(), "4", "5", "6", "999", "0");

        Assert.Equal(3, consola.Errores.Count);
        Assert.Contains("[EstructuraVaciaException]", consola.Errores[0]);
        Assert.Contains("[EstructuraVaciaException]", consola.Errores[1]);
        Assert.Contains("[ClaveNoEncontradaException]", consola.Errores[2]);
    }

    [Fact]
    public void Recepcion_BufferEstaticoLleno_ReportaLaContrapresion()
    {
        ConsolaFalsa consola = Correr((c, k, l) => new MenuRecepcionDespacho(c, k, l), Contexto(TipoBuffer.Estatico), "2", "60", "0");

        Assert.Contains("[DesbordamientoException]", consola.Salida);
        Assert.Contains("se registraron 50 de 60", consola.Salida);
    }

    [Fact]
    public void Catalogo_BuscarListarRangoYMetricas()
    {
        ContextoAplicacion contexto = Contexto();
        Registrar(contexto, 30);
        int guias = contexto.Catalogo.Contar;

        ConsolaFalsa consola = Correr(
            (c, k, l) => new MenuCatalogo(c, k, l),
            contexto,
            "1", "GUIA-000001",
            "1", "GUIA-555555",
            "2", "", "q",
            "3", "GUIA-000001", "GUIA-000005",
            "3", "GUIA-900000", "GUIA-900010",
            "4", "0");

        Assert.Contains("Encontrada: GUIA-000001", consola.Salida);
        Assert.Contains("Tabla hash (O(1) promedio):", consola.Salida);
        Assert.Contains("Busqueda secuencial (O(n)):", consola.Salida);
        Assert.Contains("la guia GUIA-555555 no existe", consola.Salida);
        Assert.Contains($"Pagina 1 de {(guias + 19) / 20}", consola.Salida);
        Assert.Contains("Pagina 2 de", consola.Salida);
        Assert.DoesNotContain("Pagina 3 de", consola.Salida); // se termino con "q"
        Assert.Contains("5 paquete(s) entre GUIA-000001 y GUIA-000005", consola.Salida);
        Assert.Contains("0 paquete(s) entre GUIA-900000 y GUIA-900010", consola.Salida);
        Assert.Contains("altura del AVL", consola.Salida);
        Assert.Empty(consola.Errores);
    }

    [Fact]
    public void Catalogo_TrazaAvlPorDefectoYPropiaYCubetasHash()
    {
        ConsolaFalsa consola = Correr(
            (c, k, l) => new MenuCatalogo(c, k, l),
            Contexto(),
            "5", "",                 // traza AVL con las claves por defecto
            "5", "7,x", "3,3", "30,10,20", // invalida, repetida y luego valida (caso ID)
            "6",                     // cubetas de la tabla hash
            "0");

        Assert.Contains("DD en 10 (fb -2)", consola.Salida);
        Assert.Contains("DI en 20 (fb -2)", consola.Salida);
        Assert.Contains("                      30(0)", consola.Salida); // dibujo final de 10,20,30,40,50,25
        Assert.Contains("'x' no es un entero", consola.Salida);
        Assert.Contains("La clave 3 esta repetida", consola.Salida);
        Assert.Contains("ID en 30 (fb +2)", consola.Salida);
        Assert.Contains("GUIA-000007 disparo el rehash 8 -> 16", consola.Salida);
        Assert.Contains("GUIA-000010 colisiono en la cubeta 3", consola.Salida);
        Assert.Contains("Tabla hash: n = 12, m = 16, factor de carga = 0.75, cadena maxima = 2, rehashes = 1", consola.Salida);
        Assert.Empty(consola.Errores);
    }

    [Fact]
    public void Flota_VerAsignarYVerCarga()
    {
        ContextoAplicacion contexto = Contexto();
        Registrar(contexto, 20);
        contexto.Despacho.ProcesarRecepcion();

        ConsolaFalsa consola = Correr((c, k, l) => new MenuFlota(c, k, l), contexto, "1", "2", "3", "3", "0");

        Assert.Contains("VAN-150  [----------] 0%", consola.Salida); // antes de asignar
        Assert.Contains("Motivo de detencion:", consola.Salida);
        Assert.Contains("Vehiculo CAM-300", consola.Salida);
        Assert.Empty(consola.Errores);
    }

    [Fact]
    public void Flota_IniciarRutaEntregarFallarYFinalizar()
    {
        ContextoAplicacion contexto = Contexto();
        Registrar(contexto, 20);
        contexto.Despacho.ProcesarRecepcion();
        contexto.Asignacion.AsignarPendientes();
        int indice = Array.FindIndex(contexto.Flota, v => v.CantidadPedidos >= 2);
        Vehiculo vehiculo = contexto.Flota[indice];
        Pedido[] carga = vehiculo.Pedidos();
        string numero = (indice + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);

        ConsolaFalsa consola = Correr(
            (c, k, l) => new MenuFlota(c, k, l),
            contexto,
            "4", numero,                            // iniciar ruta
            "5", numero, "1",                       // confirmar la entrega del primer pedido
            "6", numero, "1", "Domicilio cerrado",  // entrega fallida del siguiente (ahora es el primero)
            "7", numero,                            // finalizar: falla, aun lleva pedidos (si le quedan)
            "1",                                    // ver flota
            "0");

        Assert.Contains("Paradas:", consola.Salida);
        Assert.Contains($"Entregado: Folio {carga[0].Folio,5}", consola.Salida);
        Assert.Contains($"Entrega fallida: Folio {carga[1].Folio,5}", consola.Salida);
        Assert.Contains("[EN RUTA]", consola.Salida);
        Assert.Equal(EstadoPedido.Entregado, carga[0].Estado);
        Assert.Equal(EstadoPedido.Despachado, carga[1].Estado);
        if (carga.Length > 2)
        {
            Assert.Single(consola.Errores);
            Assert.Contains("ReglaDeNegocioException", consola.Errores[0]);
            Assert.Equal(EstadoVehiculo.EnRuta, vehiculo.Estado);
        }
        else
        {
            Assert.Empty(consola.Errores);
            Assert.Equal(EstadoVehiculo.EnBase, vehiculo.Estado);
        }
    }

    [Fact]
    public void Flota_ConfirmarEntregaSinVehiculosEnRuta_AvisaSinPedirDatos()
    {
        ConsolaFalsa consola = Correr((c, k, l) => new MenuFlota(c, k, l), Contexto(), "5", "6", "0");

        Assert.Equal(2, CantidadDe(consola.Salida, "Ningun vehiculo esta en ruta."));
        Assert.Empty(consola.Errores);
        Assert.Equal(0, consola.EntradasRestantes);
    }

    [Fact]
    public void Rutas_NodosMatrizRutaConTrazaInalcanzableYRecorridoSinCarga()
    {
        ConsolaFalsa consola = Correr(
            (c, k, l) => new MenuRutas(c, k, l),
            Contexto(),
            "1", "2",
            "3", "alm-01", "dom-07", "s",
            "3", "ALM-01", "DOM-12", "n",
            "4", "1", "0");

        Assert.Contains("18 nodos, 45 aristas dirigidas.", consola.Salida);
        Assert.Contains("ALM-01 |      0 |     25 |    8.5 |     12 |      - |      -", consola.Salida);
        Assert.Contains("Dijkstra desde 'ALM-01'", consola.Salida);
        Assert.Contains("Ruta ALM-01 -> DOM-07: 24.0 km", consola.Salida);
        Assert.Contains("no tiene pedidos cargados", consola.Salida);
        Assert.Contains("[CaminoInexistenteException]", Assert.Single(consola.Errores));
    }

    [Fact]
    public void Rutas_RecorridoDeUnVehiculoConCarga()
    {
        ContextoAplicacion contexto = Contexto();
        Registrar(contexto, 15);
        contexto.Despacho.ProcesarRecepcion();
        contexto.Asignacion.AsignarPendientes();

        ConsolaFalsa consola = Correr((c, k, l) => new MenuRutas(c, k, l), contexto, "4", "3", "0");

        Assert.Contains("Paradas: ALM-01 ->", consola.Salida);
        Assert.Contains("Recorrido desde ALM-01:", consola.Salida);
    }

    [Fact]
    public void Lotes_OrdenarConCriterioAlgoritmoYTamano()
    {
        ConsolaFalsa consola = Correr((c, k, l) => new MenuLotes(c, k, l), Contexto(), "1", "1", "2", "n", "100", "1", "3", "1", "s", "50", "0");

        Assert.Contains("100 paquetes ordenados por Peso (ascendente) con MergeSort", consola.Salida);
        Assert.Contains("50 paquetes ordenados por Urgencia (descendente) con QuickSort", consola.Salida);
        Assert.Contains("15. GUIA-", consola.Salida);
        Assert.DoesNotContain("16. GUIA-", consola.Salida);
    }

    [Fact]
    public void Auditoria_DeshacerVacioBitacoraYPilas()
    {
        ConsolaFalsa consola = Correr((c, k, l) => new MenuAuditoria(c, k, l), Contexto(), "1", "2", "3", "4", "0");

        Assert.Equal(2, consola.Errores.Count); // deshacer y rehacer sin operaciones
        Assert.Contains("La bitacora esta vacia.", consola.Salida);
        Assert.Contains("Pila de deshacer (0 de 500)", consola.Salida);
    }

    [Fact]
    public void Auditoria_DespuesDeDespachar_DeshacerYVerLaPila()
    {
        ContextoAplicacion contexto = Contexto();
        Registrar(contexto, 5);
        contexto.Despacho.ProcesarRecepcion();
        Correr((c, k, l) => new MenuRecepcionDespacho(c, k, l), contexto, "5", "5", "0");

        ConsolaFalsa consola = Correr((c, k, l) => new MenuAuditoria(c, k, l), contexto, "4", "1", "2", "3", "0");

        Assert.Contains("cima -> Despachar pedido", consola.Salida);
        Assert.Contains("Deshecho: Despachar pedido", consola.Salida);
        Assert.Contains("Rehecho: Despachar pedido", consola.Salida);
        Assert.Contains("Deshacer ", consola.Salida); // tipo en la bitacora
        Assert.Empty(consola.Errores);
    }

    [Fact]
    public void CasosBorde_EjecutarTodos_MuestraCadaExcepcionYSuEstructura()
    {
        ConsolaFalsa consola = Correr((c, k, l) => new MenuCasosBorde(c, k, l), Contexto(), "9", "0");

        string[] esperadas =
        {
            "CaminoInexistenteException", "EstructuraVaciaException", "EstructuraVaciaException",
            "DesbordamientoException", "ClaveNoEncontradaException", "ReglaDeNegocioException",
            "ReglaDeNegocioException", "ReglaDeNegocioException", // reparto: entregar sin estar EnRuta; cargar un vehiculo EnRuta
        };
        Assert.Equal(esperadas.Length, consola.Errores.Count);
        for (int i = 0; i < esperadas.Length; i++)
        {
            Assert.Contains(esperadas[i], consola.Errores[i]);
        }

        Assert.Equal(8, CantidadDe(consola.Salida, "  Estructura: "));
        Assert.Contains("Rechazado folio", consola.Salida);
        Assert.Contains("solo se entregan pedidos EnRuta", consola.Errores[6]);
        Assert.Contains("esta en ruta: no acepta carga", consola.Errores[7]);
    }

    [Fact]
    public void MenuPrincipal_ErrorInesperadoEnUnSubmenu_SeMuestraYSeSigue()
    {
        var consola = new ConsolaFalsa("1", "1", "0");
        var lector = new LectorEntrada(consola);
        var principal = new MenuPrincipal(consola, lector, new IMenu[] { new MenuQueFalla() });

        principal.Ejecutar();

        Assert.Equal(2, CantidadDe(consola.Salida, "Error inesperado (NullReferenceException)"));
        Assert.Equal(0, consola.EntradasRestantes);
    }

    private sealed class MenuQueFalla : IMenu
    {
        public string Titulo => "Menu defectuoso";

        public void Ejecutar() => throw new NullReferenceException("defecto simulado");
    }

    private static int CantidadDe(string texto, string buscado)
    {
        int cuenta = 0;
        for (int i = texto.IndexOf(buscado, StringComparison.Ordinal); i >= 0; i = texto.IndexOf(buscado, i + 1, StringComparison.Ordinal))
        {
            cuenta++;
        }

        return cuenta;
    }
}
