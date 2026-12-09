using System.Net;
using System.Text.RegularExpressions;
using Logistica.Web.Api;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Logistica.Tests.Web;

public sealed class ArchivosEstaticosTests
{
    private static string Wwwroot()
    {
        for (DirectoryInfo? dir = new(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Logistica.slnx")))
            {
                return Path.Combine(dir.FullName, "src", "Logistica.Web", "wwwroot");
            }
        }

        throw new DirectoryNotFoundException("No se encontro la raiz del repositorio.");
    }

    [Theory]
    [InlineData("/", "text/html")]
    [InlineData("/index.html", "text/html")]
    [InlineData("/js/api.js", "text/javascript")]
    [InlineData("/js/paginas/despacho.js", "text/javascript")]
    [InlineData("/css/estilos.css", "text/css")]
    [InlineData("/js/mapa.js", "text/javascript")]
    [InlineData("/js/reproductor.js", "text/javascript")]
    [InlineData("/js/paginas/red.js", "text/javascript")]
    [InlineData("/js/paginas/flota.js", "text/javascript")]
    [InlineData("/js/paginas/pedidos.js", "text/javascript")]
    [InlineData("/js/paginas/clientes.js", "text/javascript")]
    public async Task ArchivosEstaticos_SeSirven(string ruta, string tipo)
    {
        using var fabrica = new WebApplicationFactory<Program>();
        using HttpClient cliente = fabrica.CreateClient();

        HttpResponseMessage respuesta = await cliente.GetAsync(ruta);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal(tipo, respuesta.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Raiz_DevuelveElIndiceConLaBarraLateral()
    {
        using var fabrica = new WebApplicationFactory<Program>();
        using HttpClient cliente = fabrica.CreateClient();

        string html = await cliente.GetStringAsync("/");

        Assert.Contains("Logística de envíos", html);
        Assert.Contains("#/despacho", html);
        Assert.Contains("Próximamente", html);
        Assert.Contains("href=\"#/red\"", html);
        Assert.Contains("href=\"#/flota\"", html);
        Assert.Contains("href=\"#/pedidos\"", html);
        Assert.Contains("href=\"#/clientes\"", html);
        Assert.True(html.IndexOf("#/pedidos", StringComparison.Ordinal) < html.IndexOf("#/despacho", StringComparison.Ordinal), "Pedidos va debajo de Dashboard");
        Assert.DoesNotContain("Red y rutas <em", html); // ya no aparece como proximamente
        Assert.Contains("Catálogo <em class=\"etiqueta-pronto\">W3</em>", html);
    }

    [Fact]
    public void Wwwroot_SinReferenciasExternas()
    {
        string[] archivos = Directory.GetFiles(Wwwroot(), "*", SearchOption.AllDirectories);
        Assert.True(archivos.Length >= 10, "Faltan archivos en wwwroot");
        foreach (string archivo in archivos)
        {
            string contenido = File.ReadAllText(archivo);
            Assert.False(Regex.IsMatch(contenido, @"https?://"), $"{Path.GetFileName(archivo)} tiene una direccion externa");
            Assert.False(Regex.IsMatch(contenido, @"(src|href)\s*=\s*[""']//"), $"{Path.GetFileName(archivo)} carga un recurso de otro origen");
        }
    }

    [Fact]
    public void Estructura_NombreDeLaClaseQueLanzo()
    {
        try
        {
            new Logistica.Estructuras.Lineales.Pila<int>().Desapilar();
        }
        catch (Exception ex)
        {
            Assert.Equal("Pila", ManejadorExcepciones.Estructura(ex));
            Assert.Equal(409, ManejadorExcepciones.EstadoHttp(ex));
        }

        Assert.Null(ManejadorExcepciones.EstadoHttp(new InvalidOperationException()));
        Assert.Equal("x", ManejadorExcepciones.Detalle(new ArgumentException("x", "p")));
    }
}
