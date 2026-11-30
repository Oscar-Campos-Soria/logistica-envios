namespace Logistica.Consola.EntradaSalida;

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
