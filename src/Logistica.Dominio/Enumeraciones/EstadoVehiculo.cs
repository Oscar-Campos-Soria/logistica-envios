namespace Logistica.Dominio.Enumeraciones;

/// <summary>Situacion de un vehiculo: en su base (acepta carga) o en ruta de reparto (no acepta carga).</summary>
public enum EstadoVehiculo
{
    /// <summary>En su nodo base: se le puede asignar carga.</summary>
    EnBase = 0,

    /// <summary>Repartiendo: no acepta carga nueva hasta regresar a la base.</summary>
    EnRuta = 1,
}
