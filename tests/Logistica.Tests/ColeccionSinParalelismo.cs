namespace Logistica.Tests;

/// <summary>
/// Coleccion de xUnit que se ejecuta SOLA, despues de las demas: para pruebas que miden la memoria de todo el proceso
/// (<see cref="GC.GetTotalMemory"/>) y no deben compartir el heap con pruebas en paralelo.
/// </summary>
[CollectionDefinition(Nombre, DisableParallelization = true)]
public sealed class ColeccionSinParalelismo
{
    /// <summary>Nombre de la coleccion.</summary>
    public const string Nombre = "Sin paralelismo";
}
