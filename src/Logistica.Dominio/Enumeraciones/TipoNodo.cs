namespace Logistica.Dominio.Enumeraciones;

/// <summary>Tipo de nodo de la red de distribucion.</summary>
public enum TipoNodo
{
    /// <summary>Almacen central (origen de las rutas).</summary>
    AlmacenCentral = 0,

    /// <summary>Centro de acopio intermedio.</summary>
    CentroAcopio = 1,

    /// <summary>Domicilio de un cliente (destino final).</summary>
    Domicilio = 2,
}
