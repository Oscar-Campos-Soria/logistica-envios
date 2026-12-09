using Logistica.Consola.Arranque;
using Logistica.Consola.Diagramas;
using Logistica.Tests.Dominio;
using Logistica.Tests.Servicios;

namespace Logistica.Tests.Consola;

public class ExportadorDiagramasTests : IDisposable
{
    private readonly string _directorio = Path.Combine(Path.GetTempPath(), "logistica-diagramas-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_directorio))
        {
            Directory.Delete(_directorio, recursive: true);
        }

        GC.SuppressFinalize(this);
    }

    [Fact]
    public void Aplicacion_ExportarDiagramas_EscribeLosDiagramasDeEstructurasEstadosYClases()
    {
        var consola = new ConsolaFalsa();

        int codigo = Aplicacion.Ejecutar(new[] { "--exportar-diagramas", _directorio }, consola, new RelojFijo(Fabrica.FechaBase));

        Assert.Equal(Aplicacion.SalidaCorrecta, codigo);
        foreach (string archivo in ExportadorDiagramas.Archivos)
        {
            Assert.True(File.Exists(Path.Combine(_directorio, archivo)), archivo);
            Assert.Contains(archivo, consola.Salida);
        }

        Assert.Equal(5 + CatalogoDiagramasClases.Archivos.Length, ExportadorDiagramas.Archivos.Length);
        Assert.True(CatalogoDiagramasClases.Archivos.Length >= 15, "Cada paquete se divide en diagramas pequenos");
        Assert.Contains("clases_web.dot", ExportadorDiagramas.Archivos);
        Assert.True(File.Exists(Path.Combine(_directorio, PruebasEscritorio.Archivo)));
        Assert.Contains(PruebasEscritorio.Archivo, consola.Salida);
        Assert.Empty(consola.Errores);
    }

    [Fact]
    public void RedLogistica_RutaMinimaEnRojoDom12EnGrisYSentidosDeLasCalles()
    {
        string dot = ExportadorDiagramas.RedLogistica();

        // Ruta minima ALM-01 -> ACO-02 -> ACO-03 -> DOM-05 -> DOM-07 (24 km).
        Assert.Contains("\"ALM-01\" -> \"ACO-02\" [label=\"12\", dir=both, color=red, penwidth=2.5];", dot);
        Assert.Contains("\"DOM-05\" -> \"DOM-07\" [label=\"1.5\", dir=both, color=red, penwidth=2.5];", dot);
        Assert.Contains("\"DOM-03\" -> \"DOM-04\" [label=\"1\"];", dot); // un solo sentido: flecha simple
        Assert.Contains("\"DOM-12\" [label=\"DOM-12\\nDomicilio Periferia (sin acceso)\", shape=ellipse, style=filled, fillcolor=gray80, fontcolor=gray40];", dot);
        Assert.DoesNotContain("\"ACO-02\" -> \"ALM-01\"", dot); // la arista de doble sentido aparece una sola vez
    }

    [Fact]
    public void EstadosPedido_LasDiezTransicionesDeLaMatriz()
    {
        string dot = ExportadorDiagramas.EstadosPedido();

        Assert.Equal(10, dot.Split(" -> ").Length - 1 - 1 - 2); // 10 transiciones + la inicial + las 2 hacia el estado final
        Assert.Contains("\"EnRuta\" -> \"Despachado\" [label=\"entrega fallida\\n[con motivo]\"];", dot);
        Assert.Contains("\"EnColaDespacho\" -> \"Despachado\" [label=\"despachar\\n[raíz del montículo]\"];", dot);
        Assert.Equal(10, dot.Split("\\n[").Length - 1); // cada transicion lleva su guarda UML
        Assert.Contains("\"Entregado\" -> fin;", dot); // notacion UML: los estados terminales llevan al pseudoestado final
        Assert.Contains("\"Cancelado\" -> fin;", dot);
        Assert.Contains("fin [shape=point, width=0.16, peripheries=2", dot);
    }

    [Fact]
    public void EstadosVehiculo_DosEstadosYDosTransiciones()
    {
        string dot = ExportadorDiagramas.EstadosVehiculo();

        Assert.Contains("\"EnBase\" -> \"EnRuta\"", dot);
        Assert.Contains("\"EnRuta\" -> \"EnBase\"", dot);
    }

    [Theory]
    [InlineData("--exportar-diagramas")]
    [InlineData("--exportar-diagramas --demo")]
    [InlineData("--demo --exportar-diagramas x")]
    public void Opciones_ExportarSinDirectorioOConDemo_SonInvalidas(string linea)
    {
        Assert.False(OpcionesArranque.IntentarLeer(linea.Split(' '), out _, out string error));
        Assert.Contains("--exportar-diagramas", error);
    }

    [Fact]
    public void Uso_NoMencionaLaOpcionOculta()
    {
        Assert.DoesNotContain("exportar", OpcionesArranque.Uso);
    }
}
