using Logistica.Dominio.Entidades;
using Logistica.Estructuras.Excepciones;
using Logistica.Servicios.Ruteo;
using Logistica.Web.Red;

namespace Logistica.Tests.Web;

public sealed class DisposicionRedTests
{
    private const double SeparacionMinima = 60;

    [Fact]
    public void Posicion_TodoNodoDeLaRedTieneCoordenadaDentroDeLaCaja()
    {
        NodoDistribucion[] nodos = RedEjemplo.Crear().Nodos();

        Assert.Equal(nodos.Length, DisposicionRed.Todas().Length);
        foreach (NodoDistribucion nodo in nodos)
        {
            PosicionNodo p = DisposicionRed.Posicion(nodo.Codigo);
            Assert.InRange(p.X, 30, DisposicionRed.Ancho - 30);
            Assert.InRange(p.Y, 30, DisposicionRed.Alto - 30);
        }
    }

    [Fact]
    public void Todas_NingunParDeNodosAMenosDe60Unidades()
    {
        PosicionNodo[] p = DisposicionRed.Todas();

        for (int i = 0; i < p.Length; i++)
        {
            for (int j = i + 1; j < p.Length; j++)
            {
                double distancia = Math.Sqrt(Math.Pow(p[i].X - p[j].X, 2) + Math.Pow(p[i].Y - p[j].Y, 2));
                Assert.True(distancia >= SeparacionMinima, $"{p[i].Codigo} y {p[j].Codigo} estan a {distancia:0.#}");
            }
        }
    }

    [Fact]
    public void Todas_NingunaCalleSeCruzaConOtra()
    {
        var red = RedEjemplo.Crear();
        var calles = new List<(string A, string B)>();
        foreach (string u in red.Grafo.Vertices())
        {
            calles.AddRange(red.Grafo.Vecinos(u).Select(v => (u, v)));
        }

        var cruces = new List<string>();
        foreach (var (a, b) in calles)
        {
            foreach (var (c, d) in calles.Where(x => new[] { a, b, x.A, x.B }.Distinct().Count() == 4))
            {
                if (SeCruzan(DisposicionRed.Posicion(a), DisposicionRed.Posicion(b), DisposicionRed.Posicion(c), DisposicionRed.Posicion(d)))
                {
                    cruces.Add($"{a}-{b} x {c}-{d}");
                }
            }
        }

        Assert.Empty(cruces);
    }

    [Fact]
    public void Posicion_Dom12EnLaEsquinaInferiorIzquierdaYAlmacenesNorteSur()
    {
        PosicionNodo dom12 = DisposicionRed.Posicion(RedEjemplo.DomicilioInaccesible);
        Assert.All(DisposicionRed.Todas(), p => Assert.True(p.X >= dom12.X && p.Y <= dom12.Y, p.Codigo));
        Assert.True(DisposicionRed.Posicion("ALM-01").Y < 100);
        Assert.True(DisposicionRed.Posicion("ALM-02").Y > 600);
    }

    [Fact]
    public void Posicion_CodigoInexistenteONulo_Lanza()
    {
        Assert.Throws<ClaveNoEncontradaException>(() => DisposicionRed.Posicion("XXX"));
        Assert.Throws<ArgumentNullException>(() => DisposicionRed.Posicion(null!));
    }

    private static bool SeCruzan(PosicionNodo a, PosicionNodo b, PosicionNodo c, PosicionNodo d)
    {
        static double Giro(PosicionNodo p, PosicionNodo q, PosicionNodo r) => ((q.X - p.X) * (r.Y - p.Y)) - ((q.Y - p.Y) * (r.X - p.X));
        return Giro(a, b, c) * Giro(a, b, d) < 0 && Giro(c, d, a) * Giro(c, d, b) < 0;
    }
}
