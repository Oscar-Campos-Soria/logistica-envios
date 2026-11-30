using Logistica.Servicios.Comun;

namespace Logistica.Tests.Servicios;

/// <summary>Reloj de prueba: devuelve una hora fija que solo cambia cuando la prueba lo pide.</summary>
public sealed class RelojFijo : IReloj
{
    public RelojFijo(DateTime ahora)
    {
        Ahora = ahora;
    }

    public DateTime Ahora { get; private set; }

    public void Avanzar(TimeSpan intervalo) => Ahora += intervalo;
}
