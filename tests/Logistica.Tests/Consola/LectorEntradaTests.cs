using Logistica.Consola.EntradaSalida;
using Logistica.Dominio.Enumeraciones;

namespace Logistica.Tests.Consola;

public class LectorEntradaTests
{
    [Fact]
    public void LeerEntero_LetrasFueraDeRangoYVacio_RepiteHastaUnValorValido()
    {
        var consola = new ConsolaFalsa("abc", "99", "", "-5", "3.5", "7");

        int valor = new LectorEntrada(consola).LeerEntero("Cuantos", 1, 10);

        Assert.Equal(7, valor);
        Assert.Equal(5, consola.Errores.Count);
        Assert.All(consola.Errores, e => Assert.Contains("entre 1 y 10", e));
    }

    [Theory]
    [InlineData("1", 1)]
    [InlineData("10", 10)]
    [InlineData("  5  ", 5)]
    public void LeerEntero_Limites_SeAceptan(string entrada, int esperado)
    {
        Assert.Equal(esperado, new LectorEntrada(new ConsolaFalsa(entrada)).LeerEntero("n", 1, 10));
    }

    [Fact]
    public void LeerEntero_FinDeEntrada_LanzaEntradaTerminada()
    {
        var consola = new ConsolaFalsa("x");

        Assert.Throws<EntradaTerminadaException>(() => new LectorEntrada(consola).LeerEntero("n", 1, 10));
        Assert.Single(consola.Errores); // la "x" se rechazo y despues se acabo la entrada
    }

    [Fact]
    public void LeerDecimal_AceptaComaOPunto_YRechazaNoFinitosYFueraDeRango()
    {
        var consola = new ConsolaFalsa("NaN", "Infinity", "1e400", "0.001", "abc", "12,5");

        double valor = new LectorEntrada(consola).LeerDecimal("Peso", 0.01, 1000);

        Assert.Equal(12.5, valor);
        Assert.Equal(5, consola.Errores.Count);
        Assert.Equal(3.25, new LectorEntrada(new ConsolaFalsa("3.25")).LeerDecimal("Peso", 0, 10));
    }

    [Fact]
    public void LeerTexto_VacioYDemasiadoLargo_SeRechazan_YSeRecortan()
    {
        var consola = new ConsolaFalsa("", "   ", "demasiado largo", "  ALM-01  ");

        string texto = new LectorEntrada(consola).LeerTexto("Codigo", 10);

        Assert.Equal("ALM-01", texto);
        Assert.Equal(3, consola.Errores.Count);
    }

    [Fact]
    public void LeerTexto_PermitirVacio_AceptaLineaVacia()
    {
        Assert.Equal(string.Empty, new LectorEntrada(new ConsolaFalsa("")).LeerTexto("Enter", 1, permitirVacio: true));
    }

    [Fact]
    public void LeerSiNo_VariantesValidasEInvalidas()
    {
        var consola = new ConsolaFalsa("quiza", "SI", "No", "s", "n");
        var lector = new LectorEntrada(consola);

        Assert.True(lector.LeerSiNo("?"));
        Assert.False(lector.LeerSiNo("?"));
        Assert.True(lector.LeerSiNo("?"));
        Assert.False(lector.LeerSiNo("?"));
        Assert.Single(consola.Errores);
    }

    [Fact]
    public void LeerEnum_MuestraLosValoresYDevuelveElElegido()
    {
        var consola = new ConsolaFalsa("0", "3", "1");

        Prioridad prioridad = new LectorEntrada(consola).LeerEnum<Prioridad>("Prioridad:");

        Assert.Equal(Prioridad.Express, prioridad);
        Assert.Contains("1) Express", consola.Salida);
        Assert.Contains("2) Estandar", consola.Salida);
        Assert.Equal(2, consola.Errores.Count);
    }

    [Fact]
    public void LeerOpcion_ImprimeOpcionesYCero()
    {
        var consola = new ConsolaFalsa("2");

        int opcion = new LectorEntrada(consola).LeerOpcion(new[] { "Uno", "Dos" }, "Salir");

        Assert.Equal(2, opcion);
        Assert.Contains("1) Uno", consola.Salida);
        Assert.Contains("0) Salir", consola.Salida);
    }

    [Fact]
    public void Constructor_ConsolaNula_LanzaArgumentNull()
    {
        Assert.Throws<ArgumentNullException>(() => new LectorEntrada(null!));
    }
}
