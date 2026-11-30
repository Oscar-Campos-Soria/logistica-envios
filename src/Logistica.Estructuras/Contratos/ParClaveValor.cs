namespace Logistica.Estructuras.Contratos;

/// <summary>
/// Par clave-valor inmutable devuelto al recorrer un <see cref="IDiccionario{TClave, TValor}"/>.
/// Es un tipo propio del proyecto (no se usa el <c>KeyValuePair</c> de .NET).
/// </summary>
/// <remarks>Es un <c>struct</c> de solo lectura: copiarlo es O(1) y no genera basura en el monton.</remarks>
/// <typeparam name="TClave">Tipo de la clave.</typeparam>
/// <typeparam name="TValor">Tipo del valor.</typeparam>
/// <param name="Clave">Clave del par.</param>
/// <param name="Valor">Valor asociado a la clave.</param>
public readonly record struct ParClaveValor<TClave, TValor>(TClave Clave, TValor Valor);
