using Logistica.Dominio.Entidades;
using Logistica.Dominio.Enumeraciones;
using Logistica.Dominio.Excepciones;

namespace Logistica.Servicios.Auditoria;

/// <summary>
/// Cambia el estado de un pedido respetando la matriz de transiciones y guarda el estado anterior para poder
/// revertir. La reversion usa <c>Pedido.CambiarEstadoPorReversion</c> (interno, exclusivo de la auditoria), porque
/// volver a un estado anterior puede no ser una transicion del flujo normal (p. ej. deshacer una cancelacion).
/// </summary>
/// <remarks>Ejecutar y Revertir: O(1) en tiempo y espacio.</remarks>
public sealed class OperacionCambiarEstado : IOperacionRevertible
{
    private readonly Pedido _pedido;
    private readonly EstadoPedido _nuevoEstado;
    private EstadoPedido? _estadoAnterior;

    /// <summary>Prepara el cambio de estado (no lo aplica hasta <see cref="Ejecutar"/>).</summary>
    /// <param name="pedido">Pedido a modificar.</param>
    /// <param name="nuevoEstado">Estado destino.</param>
    /// <exception cref="ArgumentNullException">Si el pedido es <c>null</c>.</exception>
    public OperacionCambiarEstado(Pedido pedido, EstadoPedido nuevoEstado)
    {
        _pedido = pedido ?? throw new ArgumentNullException(nameof(pedido));
        _nuevoEstado = nuevoEstado;
    }

    /// <inheritdoc/>
    public string Descripcion => _estadoAnterior is EstadoPedido anterior
        ? $"Cambiar estado del pedido {_pedido.Folio}: {anterior} -> {_nuevoEstado}"
        : $"Cambiar estado del pedido {_pedido.Folio} a {_nuevoEstado}";

    /// <summary>Aplica la transicion y recuerda el estado anterior.</summary>
    /// <exception cref="TransicionEstadoInvalidaException">Si la transicion no esta permitida (nada cambia).</exception>
    public void Ejecutar()
    {
        _estadoAnterior = _pedido.CambiarEstado(_nuevoEstado);
    }

    /// <summary>Restaura el estado anterior.</summary>
    /// <exception cref="ReglaDeNegocioException">Si no se ha ejecutado o si el pedido cambio de estado fuera de la auditoria.</exception>
    public void Revertir()
    {
        if (_estadoAnterior is not EstadoPedido anterior)
        {
            throw new ReglaDeNegocioException("No se puede revertir una operacion que no se ha ejecutado.");
        }

        if (_pedido.Estado != _nuevoEstado)
        {
            throw new ReglaDeNegocioException(
                $"No se puede revertir: el pedido {_pedido.Folio} esta {_pedido.Estado}, se esperaba {_nuevoEstado}.");
        }

        _pedido.CambiarEstadoPorReversion(anterior);
    }
}
