using Logistica.Dominio.Entidades;
using Logistica.Dominio.Enumeraciones;
using Logistica.Dominio.Excepciones;
using Logistica.Servicios.Auditoria;
using Logistica.Servicios.Ruteo;

namespace Logistica.Servicios.Reparto;

/// <summary>Operacion revertible "finalizar ruta": un vehiculo en ruta y sin pedidos regresa a su base. Revertir lo devuelve a ruta.</summary>
/// <remarks>Ejecutar y Revertir O(1) promedio; espacio O(1).</remarks>
public sealed class OperacionFinalizarRuta : IOperacionRevertible
{
    private readonly ServicioReparto _reparto;
    private readonly Vehiculo _vehiculo;
    private RecorridoVehiculo? _recorrido;

    internal OperacionFinalizarRuta(ServicioReparto reparto, Vehiculo vehiculo)
    {
        _reparto = reparto;
        _vehiculo = vehiculo;
    }

    /// <inheritdoc/>
    public string Descripcion => $"Finalizar ruta del vehiculo {_vehiculo.Placa}";

    /// <inheritdoc/>
    /// <exception cref="ReglaDeNegocioException">Si el vehiculo esta en base o todavia lleva pedidos.</exception>
    public void Ejecutar()
    {
        if (_vehiculo.Estado != EstadoVehiculo.EnRuta)
        {
            throw new ReglaDeNegocioException($"El vehiculo {_vehiculo.Placa} ya esta en su base.");
        }

        if (_vehiculo.CantidadPedidos > 0)
        {
            throw new ReglaDeNegocioException(
                $"El vehiculo {_vehiculo.Placa} todavia lleva {_vehiculo.CantidadPedidos} pedido(s): confirme su entrega o registrela como fallida.");
        }

        _vehiculo.RegresarABase();
        _recorrido = _reparto.QuitarRecorrido(_vehiculo.Placa);
    }

    /// <inheritdoc/>
    /// <exception cref="ReglaDeNegocioException">Si el vehiculo ya no esta en base vacio (se le asigno carga o salio otra vez).</exception>
    public void Revertir()
    {
        if (_vehiculo.Estado != EstadoVehiculo.EnBase || _vehiculo.CantidadPedidos > 0)
        {
            throw new ReglaDeNegocioException($"No se puede revertir: el vehiculo {_vehiculo.Placa} ya recibio carga o salio de nuevo.");
        }

        _vehiculo.IniciarRuta();
        if (_recorrido is not null)
        {
            _reparto.GuardarRecorrido(_vehiculo.Placa, _recorrido);
        }
    }
}
