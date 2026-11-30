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

/// <summary>
/// Abstraccion de la consola. La aplicacion solo habla con esta interfaz: en produccion la implementa
/// <see cref="ConsolaSistema"/> y en las pruebas una consola falsa con entradas programadas y salida capturada.
/// </summary>
public interface IConsola
{
    /// <summary>Escribe texto sin salto de linea.</summary>
    /// <param name="texto">Texto.</param>
    void Escribir(string texto);

    /// <summary>Escribe texto y un salto de linea.</summary>
    /// <param name="texto">Texto (vacio = solo el salto).</param>
    void EscribirLinea(string texto = "");

    /// <summary>Escribe una linea con el color del tipo de mensaje.</summary>
    /// <param name="texto">Texto.</param>
    /// <param name="color">Tipo de mensaje.</param>
    void EscribirColor(string texto, ColorMensaje color);

    /// <summary>Lee una linea; <c>null</c> si la entrada se acabo.</summary>
    /// <returns>La linea leida o <c>null</c>.</returns>
    string? LeerLinea();

    /// <summary>Espera a que el usuario presione Enter.</summary>
    void Pausar();

    /// <summary>Limpia la pantalla (si es posible).</summary>
    void Limpiar();
}
