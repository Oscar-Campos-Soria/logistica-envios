using Logistica.Consola;
using Logistica.Consola.Arranque;
using Logistica.Consola.Demo;
using Logistica.Tests.Dominio;
using Logistica.Tests.Servicios;

namespace Logistica.Tests.Consola;

public class AplicacionTests
{
    private static RelojFijo Reloj() => new(Fabrica.FechaBase);

    [Fact]
    public void OpcionesArranque_ArgumentosValidos()
    {
        Assert.True(OpcionesArranque.IntentarLeer(Array.Empty<string>(), out OpcionesArranque vacio, out _));
        Assert.False(vacio.Demo);
        Assert.Equal(ContextoAplicacion.SemillaPorDefecto, vacio.Semilla);

        Assert.True(OpcionesArranque.IntentarLeer(new[] { "--demo", "--sin-pausa", "--semilla", "7" }, out OpcionesArranque demo, out string error));
        Assert.Equal(new OpcionesArranque(true, true, 7), demo);
        Assert.Equal(string.Empty, error);
    }

    [Theory]
    [InlineData("--semilla")]
    [InlineData("--semilla", "x")]
    [InlineData("--otro")]
    [InlineData("--sin-pausa")]
    public void OpcionesArranque_ArgumentosInvalidos(params string[] args)
    {
        Assert.False(OpcionesArranque.IntentarLeer(args, out _, out string error));
        Assert.NotEmpty(error);
    }

    [Fact]
    public void Ejecutar_ArgumentosInvalidos_DevuelveCodigo2YMuestraElUso()
    {
        var consola = new ConsolaFalsa();

        Assert.Equal(Aplicacion.SalidaArgumentosInvalidos, Aplicacion.Ejecutar(new[] { "--xyz" }, consola, Reloj()));
        Assert.Contains(OpcionesArranque.Uso, consola.Salida);
    }

    [Fact]
    public void Demo_SinPausa_CorreCompletaConTodasLasSecciones()
    {
        var consola = new ConsolaFalsa();

        int codigo = Aplicacion.Ejecutar(new[] { "--demo", "--sin-pausa" }, consola, Reloj());

        Assert.Equal(Aplicacion.SalidaCorrecta, codigo);
        foreach (string titulo in GuionDemostracion.TitulosSecciones)
        {
            Assert.Contains($"--- {titulo} ---", consola.Salida);
        }

        Assert.Contains("=== Fin de la demostracion ===", consola.Salida);
        Assert.Equal(0, consola.Pausas);
        Assert.Equal(8, consola.Errores.Count); // solo los 8 casos de borde, que son a proposito
        Assert.All(consola.Errores, e => Assert.Contains("Excepcion controlada", e));
        Assert.Contains("Ruta ALM-01 -> DOM-07: 24.0 km", consola.Salida);
        Assert.Contains("Deshacer (cima de la pila): Despachar pedido", consola.Salida);
    }

    [Fact]
    public void Demo_ConPausa_PausaUnaVezPorSeccion()
    {
        var consola = new ConsolaFalsa();

        Aplicacion.Ejecutar(new[] { "--demo" }, consola, Reloj());

        Assert.Equal(GuionDemostracion.TitulosSecciones.Length, consola.Pausas);
    }

    [Fact]
    public void Demo_MismaSemilla_MismaSalidaSalvoTiempos()
    {
        var a = new ConsolaFalsa();
        var b = new ConsolaFalsa();

        Aplicacion.Ejecutar(new[] { "--demo", "--sin-pausa", "--semilla", "7" }, a, Reloj());
        Aplicacion.Ejecutar(new[] { "--demo", "--sin-pausa", "--semilla", "7" }, b, Reloj());

        Assert.Equal(SinTiempos(a.Salida), SinTiempos(b.Salida));
    }

    private static string SinTiempos(string salida) =>
        System.Text.RegularExpressions.Regex.Replace(salida, @"[0-9.]+ (us|ms)", "T");

    [Fact]
    public void Interactivo_GuionCompleto_GenerarProcesarDespacharDeshacerYSalir()
    {
        var consola = new ConsolaFalsa(
            "2",                     // buffer dinamico
            "1", "2", "10", "3", "5", "0",   // recepcion: generar 10, procesar, despachar, volver
            "6", "1", "4", "0",      // auditoria: deshacer, ver pila, volver
            "0");                    // salir

        int codigo = Aplicacion.Ejecutar(Array.Empty<string>(), consola, Reloj());

        Assert.Equal(Aplicacion.SalidaCorrecta, codigo);
        Assert.Contains("10 pedido(s) registrados en el buffer.", consola.Salida);
        Assert.Contains("10 pedido(s) procesados", consola.Salida);
        Assert.Contains("Despachado: Folio", consola.Salida);
        Assert.Contains("Deshecho: Despachar pedido", consola.Salida);
        Assert.Contains("Pila de deshacer (0 de 500)", consola.Salida);
        Assert.Contains("Hasta luego.", consola.Salida);
        Assert.Empty(consola.Errores);
    }

    [Fact]
    public void Interactivo_LaEntradaSeAcabaDentroDeUnSubmenu_TerminaLimpio()
    {
        var consola = new ConsolaFalsa("1", "2", "1", "3");

        int codigo = Aplicacion.Ejecutar(Array.Empty<string>(), consola, Reloj());

        Assert.Equal(Aplicacion.SalidaCorrecta, codigo);
        Assert.Contains("Fin de la entrada: la aplicacion termina.", consola.Salida);
    }

    [Theory]
    [InlineData(20261129)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void Interactivo_500LineasDeBasura_NoTumbaLaAplicacionYTerminaLimpio(int semilla)
    {
        // Sin "0" (Salir/Volver): asi la basura no puede cerrar la aplicacion antes de tiempo y se consumen las 500
        // lineas recorriendo los submenus; la aplicacion debe terminar por FIN DE LA ENTRADA sin caerse.
        string[] fichas =
        {
            "", " ", "abc", "-1", "1", "2", "3", "4", "5", "6", "7", "8", "9", "10", "15", "999", "1e9", "NaN",
            "s", "n", "si", "q", "GUIA-000001", "GUIA-", "ALM-01", "DOM-12", "dom-07", ";DROP TABLE;", "\t", "1.5", "%%%",
        };
        var azar = new Random(semilla);
        var basura = new string[500];
        for (int i = 0; i < basura.Length; i++)
        {
            basura[i] = fichas[azar.Next(fichas.Length)];
        }

        var consola = new ConsolaFalsa(basura);

        int codigo = Aplicacion.Ejecutar(Array.Empty<string>(), consola, Reloj());

        Assert.Equal(Aplicacion.SalidaCorrecta, codigo);
        Assert.Equal(0, consola.EntradasRestantes);
        Assert.DoesNotContain("Error inesperado", consola.Salida);
        Assert.Contains("Fin de la entrada: la aplicacion termina.", consola.Salida);
        Assert.True(consola.Errores.Count > 50, $"Solo {consola.Errores.Count} errores: la basura casi no se valido");
    }
}

public class DemoPendientesDeCargaTests
{
    [Fact]
    public void Demo_Seccion6_AsignaLosFolios6Y8DespachadosEnLaSeccion3()
    {
        var consola = new ConsolaFalsa();

        Aplicacion.Ejecutar(new[] { "--demo", "--sin-pausa" }, consola, new RelojFijo(Fabrica.FechaBase));

        string seccion6 = consola.Salida[consola.Salida.IndexOf("--- 6.", StringComparison.Ordinal)..consola.Salida.IndexOf("--- 7.", StringComparison.Ordinal)];
        Assert.Contains("Folio     6 ->", seccion6);
        Assert.Contains("Folio     8 ->", seccion6);
    }
}

public class DemoRepartoTests
{
    [Fact]
    public void Demo_Seccion9_Cam300IniciaRutaEntregaDosFallaUnaYDeshaceLaFallida()
    {
        var consola = new ConsolaFalsa();

        Aplicacion.Ejecutar(new[] { "--demo", "--sin-pausa" }, consola, new RelojFijo(Fabrica.FechaBase));

        string seccion9 = consola.Salida[consola.Salida.IndexOf("--- 9.", StringComparison.Ordinal)..consola.Salida.IndexOf("--- 10.", StringComparison.Ordinal)];
        Assert.Contains("CAM-300 sale a ruta con 7 pedido(s)", seccion9);
        Assert.Equal(2, seccion9.Split("Entregado: Folio").Length - 1);
        Assert.Contains("Entrega fallida: Folio", seccion9);
        Assert.Contains("Deshacer (cima de la pila): Entrega fallida del pedido", seccion9);
        Assert.Contains("CAM-300  [##", seccion9);
        Assert.Contains("[EN RUTA]", seccion9);
        Assert.Contains("5 pedido(s)", seccion9); // 7 - 2 entregados; la fallida se deshizo y sigue a bordo
        Assert.Contains("Entregados: 2 | entregas fallidas: 0", seccion9);
        Assert.Equal(11, GuionDemostracion.TitulosSecciones.Length);
    }
}

public class DemoTrazasTests
{
    [Fact]
    public void Demo_Seccion5_TrazaDelAvlConSusRotacionesYTrazaHashConColisionYRehash()
    {
        var consola = new ConsolaFalsa();

        Aplicacion.Ejecutar(new[] { "--demo", "--sin-pausa" }, consola, new RelojFijo(Fabrica.FechaBase));

        string seccion5 = consola.Salida[consola.Salida.IndexOf("--- 5.", StringComparison.Ordinal)..consola.Salida.IndexOf("--- 6.", StringComparison.Ordinal)];
        Assert.Contains("DD en 10 (fb -2)", seccion5);
        Assert.Contains("DD en 30 (fb -2)", seccion5);
        Assert.Contains("DI en 20 (fb -2)", seccion5);
        Assert.Contains(" 10(0)         25(0)                50(0)", seccion5);
        Assert.Contains("GUIA-000007 disparo el rehash 8 -> 16", seccion5);
        Assert.Contains("colisiono en la cubeta", seccion5);
        Assert.Contains("rehashes = 1", seccion5);
    }
}

