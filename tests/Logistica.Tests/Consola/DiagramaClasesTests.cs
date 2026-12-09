using Logistica.Consola.Diagramas;
using Logistica.Dominio.Entidades;
using Logistica.Estructuras.Contratos;
using Logistica.Estructuras.Excepciones;
using Logistica.Estructuras.Lineales;
using Logistica.Estructuras.NoLineales;
using Logistica.Estructuras.NoLineales.Arboles;
using Logistica.Estructuras.NoLineales.Hash;

namespace Logistica.Tests.Consola;

/// <summary>Diagramas de clases UML generados por reflexion desde los ensamblados reales (CP10b, Parte F.2).</summary>
public class DiagramaClasesTests
{
    [Theory]
    [InlineData(typeof(int), "int")]
    [InlineData(typeof(string), "string")]
    [InlineData(typeof(double?[][]), "double?[][]")]
    [InlineData(typeof(ColaPrioridad<,>), "ColaPrioridad<TElemento, TPrioridad>")]
    [InlineData(typeof(ArregloDinamico<string>), "ArregloDinamico<string>")]
    [InlineData(typeof((int, string)), "(int, string)")]
    public void Nombre_TiposDeCSharp_NotacionLegible(Type tipo, string esperado)
    {
        Assert.Equal(esperado, FormatoUml.Nombre(tipo));
    }

    [Fact]
    public void Escapar_CaracteresEspecialesDeLosRegistros()
    {
        Assert.Equal("Pila\\<T\\> \\| \\{x\\} \\\"y\\\"", FormatoUml.Escapar("Pila<T> | {x} \"y\""));
    }

    [Fact]
    public void Generar_PilaYListas_ImplementacionYComposicionConSusNodos()
    {
        string dot = DiagramaClases.Generar("Prueba", new[] { typeof(IPila<>), typeof(Pila<>), typeof(ListaEnlazada<>), typeof(NodoLista<>) });

        Assert.Contains("\"Pila\" -> \"IPila\" [style=dashed, arrowhead=empty];", dot);
        Assert.Contains("\"ListaEnlazada\" -> \"NodoLista\" [dir=both, arrowtail=diamond, arrowhead=vee", dot);
        Assert.Contains("\"NodoLista\" -> \"NodoLista\"", dot); // auto-asociacion: Siguiente y Anterior
        Assert.Contains("«interface»", dot);
        Assert.Contains("+ Apilar(T) : void", dot);
        Assert.StartsWith("digraph \"Prueba\" {", dot);
        Assert.EndsWith("}\n", dot);
    }

    [Fact]
    public void Generar_Excepciones_HerenciaConTrianguloHueco()
    {
        string dot = DiagramaClases.Generar("Excepciones", new[] { typeof(EstructuraDatosException), typeof(EstructuraVaciaException) });

        Assert.Contains("\"EstructuraVaciaException\" -> \"EstructuraDatosException\" [arrowhead=empty];", dot);
        Assert.Contains("«abstract»", dot);
    }

    [Fact]
    public void Generar_TiposInternos_NodosDelAvlYLaTablaHash()
    {
        Type[] tipos = DiagramaClases.Tipos(typeof(ArbolAvl<,>).Assembly, "ArbolAvl", "NodoAvl", "TablaHash", "NodoHash", "IDiccionario");
        string dot = DiagramaClases.Generar("No lineales", tipos);

        Assert.Contains("\"ArbolAvl\" -> \"IDiccionario\" [style=dashed, arrowhead=empty];", dot);
        Assert.Contains("\"TablaHash\" -> \"IDiccionario\" [style=dashed, arrowhead=empty];", dot);
        Assert.Contains("\"ArbolAvl\" -> \"NodoAvl\"", dot);
        Assert.Contains("\"TablaHash\" -> \"NodoHash\"", dot);
        Assert.Contains("«internal»", dot);
        Assert.Equal(typeof(TablaHash<,>), tipos[2]);
    }

    [Fact]
    public void Generar_Enumeracion_MuestraSusValores()
    {
        string dot = DiagramaClases.Generar("Dominio", new[] { typeof(Pedido), typeof(Logistica.Dominio.Enumeraciones.EstadoPedido) });

        Assert.Contains("«enumeration»", dot);
        Assert.Contains("EnColaDespacho\\l", dot);
        Assert.Contains("\"Pedido\" -> \"EstadoPedido\" [dir=both, arrowtail=diamond", dot); // campo de valor: composicion
    }

    [Fact]
    public void Generar_MuchosMetodos_SeRecortanConUnaLineaDeResumen()
    {
        string dot = DiagramaClases.Generar("Lista", new[] { typeof(ListaEnlazada<>) });

        Assert.Matches(@"… \(\+\d+ más\)", dot);
    }

    [Fact]
    public void Tipos_NombreInexistente_Lanza()
    {
        Assert.Throws<InvalidOperationException>(() => DiagramaClases.Tipos(typeof(Pila<>).Assembly, "NoExiste"));
    }

    [Fact]
    public void Catalogo_TodosLosDiagramasSeGeneranIncluidoElDeLaCapaWeb()
    {
        (string Archivo, string Contenido)[] diagramas = CatalogoDiagramasClases.Generar();

        Assert.Equal(CatalogoDiagramasClases.Archivos, diagramas.Select(d => d.Archivo).ToArray());
        Assert.All(diagramas, d => Assert.Equal(d.Contenido.Count(c => c == '{'), d.Contenido.Count(c => c == '}')));
        string web = diagramas.Single(d => d.Archivo == "clases_web.dot").Contenido;
        Assert.Contains("\"SesionDemo\" -> \"EstadoSesion\"", web);
        string endpoints = diagramas.Single(d => d.Archivo == "clases_web_endpoints_red.dot").Contenido;
        Assert.Contains("\"EndpointsRed\" -> \"SesionDemo\" [style=dashed, arrowhead=vee, label=\"«usa»\"];", endpoints);
        Assert.Contains("\"DisposicionRed\" -> \"PosicionNodo\"", web);
        Assert.Contains("\"ManejadorExcepciones\" [label=", web);
        string dtos = diagramas.Single(d => d.Archivo == "clases_web_dtos_red.dot").Contenido;
        Assert.Contains("\"RedDto\" -> \"NodoRedDto\" [dir=both, arrowtail=diamond", dtos);
        Assert.Contains("rankdir=RL", web);
        string servicios = diagramas.Single(d => d.Archivo == "clases_servicios_despacho.dot").Contenido;
        string auditoria = diagramas.Single(d => d.Archivo == "clases_servicios_auditoria.dot").Contenido;
        Assert.Contains("\"OperacionDespachar\" -> \"IOperacionRevertible\" [style=dashed, arrowhead=empty];", auditoria);
        Assert.Contains("\"BufferRecepcionEstatico\" -> \"IBufferRecepcion\" [style=dashed, arrowhead=empty];", servicios);
    }

    [Fact]
    public void Generar_SinTituloDentroDeLaImagen_YLineasDeMiembroAcotadas()
    {
        string dot = DiagramaClases.Generar("Titulo que no debe dibujarse", new[] { typeof(ListaEnlazada<>), typeof(Logistica.Servicios.Despacho.ServicioDespacho) });

        Assert.DoesNotContain("label=\"Titulo que no debe dibujarse\"", dot);
        string[] lineas = dot.Split("\\l");
        Assert.All(lineas.Skip(1).SkipLast(1), l =>
        {
            string miembro = l[(l.LastIndexOfAny(new[] { '|', '{' }) + 1)..];
            Assert.True(miembro.Replace("\\", string.Empty).Length <= DiagramaClases.LongitudMaximaLinea, miembro);
        });
        Assert.Contains("…", dot);
    }
}
