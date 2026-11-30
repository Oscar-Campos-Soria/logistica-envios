namespace Logistica.Estructuras.NoLineales.Arboles;

/// <summary>Receptor opcional de las rotaciones del AVL (patron observador sin eventos de C#).</summary>
/// <typeparam name="TClave">Tipo de la clave.</typeparam>
internal interface IRegistroRotaciones<TClave>
{
    /// <summary>Se llama justo antes de aplicar la rotacion.</summary>
    void Registrar(RotacionAvl<TClave> rotacion);
}
