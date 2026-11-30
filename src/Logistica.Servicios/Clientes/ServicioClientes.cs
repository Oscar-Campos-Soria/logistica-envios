using System.Diagnostics.CodeAnalysis;
using Logistica.Dominio.Entidades;
using Logistica.Estructuras.Excepciones;
using Logistica.Estructuras.Lineales;
using Logistica.Estructuras.NoLineales.Hash;

namespace Logistica.Servicios.Clientes;

/// <summary>Directorio de clientes: <see cref="TablaHash{TClave, TValor}"/> id -&gt; cliente, mas el orden de alta.</summary>
/// <remarks>Espacio O(n).</remarks>
public sealed class ServicioClientes
{
    private readonly TablaHash<int, Cliente> _porId = new();
    private readonly ArregloDinamico<Cliente> _orden = new();

    /// <summary>Numero de clientes.</summary>
    public int Contar => _porId.Contar;

    /// <summary>Da de alta un cliente.</summary>
    /// <remarks>Tiempo O(1) promedio, espacio O(1) amortizado.</remarks>
    /// <param name="cliente">Cliente nuevo.</param>
    /// <exception cref="ArgumentNullException">Si el cliente es <c>null</c>.</exception>
    /// <exception cref="ClaveDuplicadaException">Si ya existe un cliente con ese id.</exception>
    public void Registrar(Cliente cliente)
    {
        ArgumentNullException.ThrowIfNull(cliente);
        _porId.Agregar(cliente.Id, cliente);
        _orden.Agregar(cliente);
    }

    /// <summary>Cliente con el id dado.</summary>
    /// <remarks>Tiempo O(1) promedio, espacio O(1).</remarks>
    /// <param name="id">Id del cliente.</param>
    /// <returns>El cliente.</returns>
    /// <exception cref="ClaveNoEncontradaException">Si no existe.</exception>
    public Cliente Obtener(int id) =>
        _porId.IntentarObtener(id, out Cliente? cliente) ? cliente : throw new ClaveNoEncontradaException($"No existe el cliente {id}.");

    /// <summary>Busca un cliente sin lanzar excepcion.</summary>
    /// <param name="id">Id del cliente.</param>
    /// <param name="cliente">Cliente encontrado; indefinido si devuelve <c>false</c>.</param>
    /// <returns><c>true</c> si existe.</returns>
    public bool IntentarObtener(int id, [MaybeNullWhen(false)] out Cliente cliente) => _porId.IntentarObtener(id, out cliente);

    /// <summary>Todos los clientes en orden de alta.</summary>
    /// <remarks>Tiempo O(n), espacio O(n).</remarks>
    /// <returns>Arreglo nuevo.</returns>
    public Cliente[] Todos() => _orden.ACopiaArreglo();
}
