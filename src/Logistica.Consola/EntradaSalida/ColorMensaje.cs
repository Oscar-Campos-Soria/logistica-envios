namespace Logistica.Consola.EntradaSalida;

/// <summary>Tipo de mensaje; la consola real lo traduce a un color.</summary>
public enum ColorMensaje
{
    /// <summary>Texto normal.</summary>
    Normal = 0,

    /// <summary>Operacion exitosa (verde).</summary>
    Exito = 1,

    /// <summary>Error controlado (rojo).</summary>
    Error = 2,

    /// <summary>Advertencia (amarillo).</summary>
    Aviso = 3,

    /// <summary>Titulo de seccion (cian).</summary>
    Titulo = 4,
}
