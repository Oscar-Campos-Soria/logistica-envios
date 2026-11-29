using Logistica.Estructuras.Excepciones;

namespace Logistica.Tests.Estructuras;

public class ExcepcionesTests
{
    public static TheoryData<Exception> TodasLasExcepciones => new()
    {
        new EstructuraVaciaException(),
        new DesbordamientoException(),
        new ClaveDuplicadaException(),
        new ClaveNoEncontradaException(),
        new ElementoNoEncontradoException(),
    };

    [Theory]
    [MemberData(nameof(TodasLasExcepciones))]
    public void ExcepcionPropia_HeredaDeBaseEInvalidOperation_ConMensajeEnEspanol(Exception excepcion)
    {
        Assert.IsAssignableFrom<EstructuraDatosException>(excepcion);
        Assert.IsAssignableFrom<InvalidOperationException>(excepcion);
        Assert.False(string.IsNullOrWhiteSpace(excepcion.Message));
        Assert.DoesNotContain("Exception of type", excepcion.Message);
    }

    [Fact]
    public void ExcepcionPropia_ConMensajeYCausa_ConservaAmbos()
    {
        var causa = new InvalidOperationException("causa");

        var excepcion = new ClaveNoEncontradaException("La guia X no existe.", causa);

        Assert.Equal("La guia X no existe.", excepcion.Message);
        Assert.Same(causa, excepcion.InnerException);
    }
}
