using Logistica.Estructuras.Excepciones;
using Logistica.Estructuras.Lineales;

namespace Logistica.Tests.Estructuras;

public class ListaEnlazadaTests
{
    private static ListaEnlazada<int> CrearCon(params int[] valores)
    {
        var lista = new ListaEnlazada<int>();
        foreach (int v in valores)
        {
            lista.AgregarAlFinal(v);
        }

        return lista;
    }

    /// <summary>Verifica que los enlaces hacia adelante y hacia atras sean coherentes.</summary>
    private static void AssertEnlacesCoherentes<T>(ListaEnlazada<T> lista, T[] esperado)
    {
        Assert.Equal(esperado.Length, lista.Contar);
        Assert.Equal(esperado, lista.ACopiaArreglo());

        var haciaAtras = new List<T>();
        for (NodoLista<T>? n = lista.Cola; n is not null; n = n.Anterior)
        {
            haciaAtras.Add(n.Valor);
        }

        haciaAtras.Reverse();
        Assert.Equal(esperado, haciaAtras);

        if (esperado.Length == 0)
        {
            Assert.Null(lista.Cabeza);
            Assert.Null(lista.Cola);
        }
        else
        {
            Assert.Null(lista.Cabeza!.Anterior);
            Assert.Null(lista.Cola!.Siguiente);
        }
    }

    [Fact]
    public void Nueva_SinElementos_VaciaConCabezaYColaNulas()
    {
        var lista = new ListaEnlazada<int>();

        Assert.True(lista.EstaVacia);
        AssertEnlacesCoherentes(lista, Array.Empty<int>());
    }

    [Fact]
    public void EliminarPrimeroYUltimo_ListaVacia_LanzanEstructuraVacia()
    {
        var lista = new ListaEnlazada<int>();

        Assert.Throws<EstructuraVaciaException>(() => lista.EliminarPrimero());
        Assert.Throws<EstructuraVaciaException>(() => lista.EliminarUltimo());
        Assert.Throws<EstructuraVaciaException>(() => lista.VerPrimero());
        Assert.Throws<EstructuraVaciaException>(() => lista.VerUltimo());
    }

    [Fact]
    public void AgregarAlFinal_VariosElementos_ConservaOrden()
    {
        var lista = CrearCon(1, 2, 3);

        AssertEnlacesCoherentes(lista, new[] { 1, 2, 3 });
        Assert.Equal(1, lista.VerPrimero());
        Assert.Equal(3, lista.VerUltimo());
    }

    [Fact]
    public void AgregarAlInicio_VariosElementos_OrdenInverso()
    {
        var lista = new ListaEnlazada<int>();
        lista.AgregarAlInicio(1);
        lista.AgregarAlInicio(2);
        lista.AgregarAlInicio(3);

        AssertEnlacesCoherentes(lista, new[] { 3, 2, 1 });
    }

    [Fact]
    public void AgregarAlInicioYAlFinal_Mezclado_EnlacesCoherentes()
    {
        var lista = new ListaEnlazada<int>();
        lista.AgregarAlFinal(2);
        lista.AgregarAlInicio(1);
        lista.AgregarAlFinal(3);

        AssertEnlacesCoherentes(lista, new[] { 1, 2, 3 });
    }

    [Fact]
    public void UnElemento_CabezaYColaSonElMismoNodo()
    {
        var lista = CrearCon(7);

        Assert.Same(lista.Cabeza, lista.Cola);
        AssertEnlacesCoherentes(lista, new[] { 7 });
    }

    [Fact]
    public void EliminarPrimero_UnicoElemento_QuedaVacia()
    {
        var lista = CrearCon(7);

        Assert.Equal(7, lista.EliminarPrimero());
        AssertEnlacesCoherentes(lista, Array.Empty<int>());
    }

    [Fact]
    public void EliminarUltimo_UnicoElemento_QuedaVacia()
    {
        var lista = CrearCon(7);

        Assert.Equal(7, lista.EliminarUltimo());
        AssertEnlacesCoherentes(lista, Array.Empty<int>());
    }

    [Fact]
    public void EliminarPrimero_VariosElementos_DevuelveCabezaYActualizaEnlaces()
    {
        var lista = CrearCon(1, 2, 3);

        Assert.Equal(1, lista.EliminarPrimero());
        AssertEnlacesCoherentes(lista, new[] { 2, 3 });
    }

    [Fact]
    public void EliminarUltimo_VariosElementos_DevuelveColaYActualizaEnlaces()
    {
        var lista = CrearCon(1, 2, 3);

        Assert.Equal(3, lista.EliminarUltimo());
        AssertEnlacesCoherentes(lista, new[] { 1, 2 });
    }

    [Fact]
    public void EliminarPrimero_NodoDesenlazado_TieneReferenciasNulas()
    {
        var lista = CrearCon(1, 2, 3);
        NodoLista<int> nodo = lista.Cabeza!;

        lista.EliminarPrimero();

        Assert.Null(nodo.Siguiente);
        Assert.Null(nodo.Anterior);
    }

    [Fact]
    public void EliminarValor_NodoIntermedio_NodoDesenlazadoTieneReferenciasNulas()
    {
        var lista = CrearCon(1, 2, 3);
        NodoLista<int> medio = lista.Cabeza!.Siguiente!;

        Assert.True(lista.Eliminar(2));

        Assert.Null(medio.Siguiente);
        Assert.Null(medio.Anterior);
        AssertEnlacesCoherentes(lista, new[] { 1, 3 });
    }

    [Theory]
    [InlineData(1, new[] { 2, 3 })]
    [InlineData(2, new[] { 1, 3 })]
    [InlineData(3, new[] { 1, 2 })]
    public void Eliminar_ValorExistente_LoQuitaYDevuelveTrue(int valor, int[] esperado)
    {
        var lista = CrearCon(1, 2, 3);

        Assert.True(lista.Eliminar(valor));
        AssertEnlacesCoherentes(lista, esperado);
    }

    [Fact]
    public void Eliminar_ValorInexistente_DevuelveFalseYNoModifica()
    {
        var lista = CrearCon(1, 2, 3);

        Assert.False(lista.Eliminar(9));
        AssertEnlacesCoherentes(lista, new[] { 1, 2, 3 });
    }

    [Fact]
    public void Eliminar_ListaVacia_DevuelveFalse()
    {
        Assert.False(new ListaEnlazada<int>().Eliminar(1));
    }

    [Fact]
    public void Eliminar_ValorDuplicado_SoloQuitaLaPrimeraAparicion()
    {
        var lista = CrearCon(1, 2, 1, 2);

        Assert.True(lista.Eliminar(2));
        AssertEnlacesCoherentes(lista, new[] { 1, 1, 2 });
    }

    [Fact]
    public void Contiene_ValoresConNull_UsaComparadorPorDefecto()
    {
        var lista = new ListaEnlazada<string?>();
        lista.AgregarAlFinal("a");
        lista.AgregarAlFinal(null);

        Assert.True(lista.Contiene("a"));
        Assert.True(lista.Contiene(null));
        Assert.False(lista.Contiene("b"));
        Assert.True(lista.Eliminar(null));
        Assert.False(lista.Contiene(null));
    }

    [Fact]
    public void Buscar_PredicadoQueSeCumple_DevuelvePrimeraCoincidencia()
    {
        var lista = CrearCon(1, 4, 6, 8);

        Assert.Equal(4, lista.Buscar(x => x % 2 == 0));
    }

    [Fact]
    public void Buscar_SinCoincidencias_LanzaElementoNoEncontrado()
    {
        var lista = CrearCon(1, 3, 5);

        Assert.Throws<ElementoNoEncontradoException>(() => lista.Buscar(x => x % 2 == 0));
    }

    [Fact]
    public void Buscar_ListaVacia_LanzaElementoNoEncontrado()
    {
        Assert.Throws<ElementoNoEncontradoException>(() => new ListaEnlazada<int>().Buscar(_ => true));
    }

    [Fact]
    public void Buscar_PredicadoNulo_LanzaArgumentNull()
    {
        Assert.Throws<ArgumentNullException>(() => CrearCon(1).Buscar(null!));
    }

    [Fact]
    public void IntentarBuscar_ConYSinCoincidencia_DevuelveBool()
    {
        var lista = CrearCon(1, 2, 3);

        Assert.True(lista.IntentarBuscar(x => x > 1, out int encontrado));
        Assert.Equal(2, encontrado);
        Assert.False(lista.IntentarBuscar(x => x > 5, out _));
    }

    [Fact]
    public void Limpiar_ConElementos_QuedaVaciaYNodosDesenlazados()
    {
        var lista = CrearCon(1, 2, 3);
        NodoLista<int> medio = lista.Cabeza!.Siguiente!;

        lista.Limpiar();

        AssertEnlacesCoherentes(lista, Array.Empty<int>());
        Assert.Null(medio.Siguiente);
        Assert.Null(medio.Anterior);
        lista.AgregarAlFinal(5);
        AssertEnlacesCoherentes(lista, new[] { 5 });
    }

    [Fact]
    public void Foreach_RecorreDeCabezaACola()
    {
        Assert.Equal(new[] { 1, 2, 3 }, CrearCon(1, 2, 3));
    }

    [Fact]
    public void Foreach_ModificarDuranteRecorrido_LanzaInvalidOperation()
    {
        var lista = CrearCon(1, 2, 3);

        Assert.Throws<InvalidOperationException>(() =>
        {
            foreach (int v in lista)
            {
                lista.AgregarAlFinal(v);
            }
        });
    }

    [Fact]
    public void Foreach_EliminarDuranteRecorrido_LanzaInvalidOperation()
    {
        var lista = CrearCon(1, 2, 3);

        Assert.Throws<InvalidOperationException>(() =>
        {
            foreach (int _ in lista)
            {
                lista.EliminarUltimo();
            }
        });
    }

    [Fact]
    public void AgregarYEliminar_1000Elementos_ContarCorrecto()
    {
        var lista = new ListaEnlazada<int>();
        for (int i = 0; i < 1000; i++)
        {
            lista.AgregarAlFinal(i);
        }

        Assert.Equal(1000, lista.Contar);
        for (int i = 0; i < 500; i++)
        {
            Assert.Equal(i, lista.EliminarPrimero());
            Assert.Equal(999 - i, lista.EliminarUltimo());
        }

        AssertEnlacesCoherentes(lista, Array.Empty<int>());
    }
}
