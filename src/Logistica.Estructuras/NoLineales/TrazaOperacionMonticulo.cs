using Logistica.Estructuras.Lineales;

namespace Logistica.Estructuras.NoLineales;

/// <summary>Traza de una operacion de la cola de prioridad: sus pasos y el arreglo del monticulo antes y despues.</summary>
/// <param name="Operacion">Encolar o Desencolar.</param>
/// <param name="Pasos">Comparaciones e intercambios, en orden.</param>
/// <param name="Antes">
/// Estado inicial. En Encolar ya incluye al nuevo en la ultima posicion; en Desencolar es el monticulo completo (el primer
/// paso es Intercambiar(0, n - 1): el ultimo sube a la raiz y la raiz queda al final para retirarse).
/// </param>
/// <param name="Despues">Estado final.</param>
/// <typeparam name="TElemento">Tipo del elemento.</typeparam>
/// <typeparam name="TPrioridad">Tipo de la prioridad.</typeparam>
public sealed record TrazaOperacionMonticulo<TElemento, TPrioridad>(
    OperacionMonticulo Operacion, PasoMonticulo[] Pasos, EntradaMonticulo<TElemento, TPrioridad>[] Antes, EntradaMonticulo<TElemento, TPrioridad>[] Despues)
{
    /// <summary>
    /// Estado del arreglo antes del primer paso y despues de cada uno (<c>Pasos.Length + 1</c> estados), aplicando los
    /// intercambios a <see cref="Antes"/>. En Desencolar, tras el primer intercambio se retira la ultima posicion.
    /// Es lo que anima la interfaz: no necesita conocer el algoritmo.
    /// </summary>
    /// <remarks>Tiempo O(p · n), espacio O(p · n), con p = pasos y n = tamano del monticulo.</remarks>
    /// <returns>Arreglo nuevo de estados.</returns>
    public EntradaMonticulo<TElemento, TPrioridad>[][] Reproducir()
    {
        var estados = new EntradaMonticulo<TElemento, TPrioridad>[Pasos.Length + 1][];
        var actual = new ArregloDinamico<EntradaMonticulo<TElemento, TPrioridad>>(Antes.Length + 1);
        foreach (EntradaMonticulo<TElemento, TPrioridad> entrada in Antes)
        {
            actual.Agregar(entrada);
        }

        estados[0] = actual.ACopiaArreglo();
        for (int k = 0; k < Pasos.Length; k++)
        {
            PasoMonticulo paso = Pasos[k];
            if (paso.Tipo == TipoPasoMonticulo.Intercambiar)
            {
                (actual[paso.I], actual[paso.J]) = (actual[paso.J], actual[paso.I]);
                if (k == 0 && Operacion == OperacionMonticulo.Desencolar)
                {
                    actual.EliminarEn(actual.Contar - 1); // la raiz extraida
                }
            }

            estados[k + 1] = actual.ACopiaArreglo();
        }

        return estados;
    }
}
