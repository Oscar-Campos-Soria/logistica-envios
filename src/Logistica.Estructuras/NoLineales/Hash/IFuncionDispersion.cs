namespace Logistica.Estructuras.NoLineales.Hash;

/// <summary>
/// Funcion de dispersion (hash) que convierte una clave en un entero sin signo de 32 bits.
/// La <see cref="TablaHash{TClave, TValor}"/> la usa para elegir la cubeta de cada clave.
/// </summary>
/// <remarks>
/// Requisito de coherencia: si dos claves son iguales segun el comparador de igualdad de la tabla,
/// <see cref="Dispersar"/> DEBE devolver el mismo valor para ambas. Lo contrario no es necesario
/// (dos claves distintas pueden colisionar; la tabla lo resuelve con encadenamiento).
/// </remarks>
/// <typeparam name="TClave">Tipo de la clave.</typeparam>
public interface IFuncionDispersion<in TClave>
{
    /// <summary>Calcula la dispersion de la clave.</summary>
    /// <param name="clave">Clave no nula.</param>
    /// <returns>Valor de dispersion de 32 bits.</returns>
    uint Dispersar(TClave clave);
}
