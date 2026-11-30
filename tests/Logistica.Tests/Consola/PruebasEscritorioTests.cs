using System.Text.Json;
using Logistica.Consola.Diagramas;

namespace Logistica.Tests.Consola;

/// <summary>
/// Pruebas de escritorio (CP10c): el JSON "obtenido" se produce ejecutando el codigo real (cola de prioridad con su traza,
/// auditoria con sus dos pilas y cola circular del buffer). Aqui se fijan los resultados clave calculados a mano.
/// </summary>
public class PruebasEscritorioTests
{
    private static JsonElement Generar() => JsonDocument.Parse(PruebasEscritorio.Json()).RootElement;

    private static long[] Folios(JsonElement arreglo) => arreglo.EnumerateArray().Select(e => e.GetInt64()).ToArray();

    [Fact]
    public void Monticulo_SeisEncolarYTresDesencolar_ExpressSalenEnOrdenDeLlegada()
    {
        JsonElement operaciones = Generar().GetProperty("monticulo").GetProperty("operaciones");

        Assert.Equal(9, operaciones.GetArrayLength());
        Assert.Equal(new long[] { 2, 4, 6, 1, 5, 3 }, Folios(operaciones[5].GetProperty("final")));
        Assert.Equal(new long[] { 2, 4, 6 }, Enumerable.Range(6, 3).Select(k => operaciones[k].GetProperty("resultado").GetInt64()).ToArray());
        Assert.Equal(new long[] { 1, 3, 5 }, Folios(operaciones[8].GetProperty("final")));
        JsonElement primerPaso = operaciones[6].GetProperty("pasos")[0];
        Assert.Equal(("Intercambiar", 0, 5), (primerPaso.GetProperty("tipo").GetString(), primerPaso.GetProperty("i").GetInt32(), primerPaso.GetProperty("j").GetInt32()));
    }

    [Fact]
    public void Pila_CuatroOperacionesDosDeshacerUnRehacerYUnaNueva_LaNuevaVaciaRehacer()
    {
        JsonElement pasos = Generar().GetProperty("pila");

        Assert.Equal(8, pasos.GetArrayLength());
        Assert.Equal(new[] { "D", "C", "B", "A" }, pasos[3].GetProperty("deshacer").EnumerateArray().Select(e => e.GetString()).ToArray());
        Assert.Equal(new[] { "C", "D" }, pasos[5].GetProperty("rehacer").EnumerateArray().Select(e => e.GetString()).ToArray());
        Assert.Equal("E", pasos[7].GetProperty("cima").GetString());
        Assert.Equal(0, pasos[7].GetProperty("rehacer").GetArrayLength());
    }

    [Fact]
    public void Cola_LlenarSacarDosMeterDosYUnaMas_DaLaVueltaYDesborda()
    {
        JsonElement pasos = Generar().GetProperty("cola");

        Assert.Equal(10, pasos.GetArrayLength());
        JsonElement vuelta = pasos[8];
        Assert.Equal(new[] { "P6", "P7", "P3", "P4", "P5" }, vuelta.GetProperty("arreglo").EnumerateArray().Select(e => e.GetString()).ToArray());
        Assert.Equal((2, 2, 5), (vuelta.GetProperty("frente").GetInt32(), vuelta.GetProperty("final").GetInt32(), vuelta.GetProperty("contar").GetInt32()));
        Assert.Equal("DesbordamientoException", pasos[9].GetProperty("resultado").GetString());
        Assert.Equal(5, pasos[9].GetProperty("contar").GetInt32());
    }

    [Fact]
    public void Json_DosEjecuciones_MismoContenido()
    {
        Assert.Equal(PruebasEscritorio.Json(), PruebasEscritorio.Json());
    }
}
