namespace Logistica.Estructuras.NoLineales;

/// <summary>Un paso de la traza del monticulo: comparacion o intercambio de las posiciones <paramref name="I"/> y <paramref name="J"/>.</summary>
/// <param name="Operacion">Encolar o Desencolar.</param>
/// <param name="I">Primera posicion (la del elemento que se mueve).</param>
/// <param name="J">Segunda posicion (su padre al flotar, su hijo al hundirse).</param>
/// <param name="Tipo">Comparar o Intercambiar.</param>
public readonly record struct PasoMonticulo(OperacionMonticulo Operacion, int I, int J, TipoPasoMonticulo Tipo);
