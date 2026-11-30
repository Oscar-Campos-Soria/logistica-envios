namespace Logistica.Estructuras.NoLineales;

/// <summary>Operacion de la <see cref="ColaPrioridad{TElemento, TPrioridad}"/> que registra la traza.</summary>
public enum OperacionMonticulo
{
    /// <summary>Insercion: el nuevo entra al final y flota.</summary>
    Encolar = 0,

    /// <summary>Extraccion de la raiz: el ultimo sube a la raiz y se hunde.</summary>
    Desencolar = 1,
}
