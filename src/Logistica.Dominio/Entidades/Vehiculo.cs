using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Logistica.Dominio.Enumeraciones;
using Logistica.Dominio.Excepciones;
using Logistica.Estructuras.Lineales;

namespace Logistica.Dominio.Entidades;

/// <summary>Vehiculo de reparto con capacidad de carga en kg y los pedidos que lleva cargados.</summary>
/// <remarks>
/// La carga se guarda en un <see cref="ArregloDinamico{T}"/> privado (n = pedidos cargados). Las comparaciones de
/// peso usan una tolerancia de <see cref="ToleranciaKg"/> para que sumas de decimales como 0.1 + 0.2 no rechacen
/// una carga que llena exactamente la capacidad.
/// </remarks>
public sealed class Vehiculo
{
    /// <summary>Tolerancia de redondeo en kg al comparar contra la capacidad.</summary>
    public const double ToleranciaKg = 1e-9;

    private readonly ArregloDinamico<Pedido> _carga = new();

    /// <summary>Crea un vehiculo vacio.</summary>
    /// <param name="placa">Placa no vacia.</param>
    /// <param name="capacidadKg">Capacidad finita mayor que 0.</param>
    /// <param name="codigoNodoBase">Codigo del nodo donde inicia sus rutas.</param>
    /// <exception cref="ArgumentException">Si la placa o el nodo base son vacios.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Si la capacidad no es positiva y finita.</exception>
    public Vehiculo(string placa, double capacidadKg, string codigoNodoBase)
    {
        Placa = Validar.Texto(placa, nameof(placa));
        CapacidadKg = Validar.Positivo(capacidadKg, nameof(capacidadKg));
        CodigoNodoBase = Validar.Texto(codigoNodoBase, nameof(codigoNodoBase));
    }

    /// <summary>Placa.</summary>
    public string Placa { get; }

    /// <summary>Capacidad maxima de carga en kg.</summary>
    public double CapacidadKg { get; }

    /// <summary>Codigo del nodo base.</summary>
    public string CodigoNodoBase { get; }

    /// <summary>En base (acepta carga) o en ruta (no acepta carga). Empieza en <see cref="EstadoVehiculo.EnBase"/>.</summary>
    public EstadoVehiculo Estado { get; private set; }

    /// <summary>Sale a ruta: a partir de aqui no acepta <see cref="Cargar"/> hasta <see cref="RegresarABase"/>.</summary>
    /// <remarks>Tiempo O(1), espacio O(1). Las reglas de negocio de la salida (tener carga, planificar el recorrido) son del
    /// servicio de reparto; aqui solo se valida el estado, para que la reversion de "finalizar ruta" sea posible.</remarks>
    /// <exception cref="ReglaDeNegocioException">Si ya esta en ruta.</exception>
    public void IniciarRuta()
    {
        if (Estado != EstadoVehiculo.EnBase)
        {
            throw new ReglaDeNegocioException($"El vehiculo {Placa} ya esta en ruta.");
        }

        Estado = EstadoVehiculo.EnRuta;
    }

    /// <summary>Regresa a su base y vuelve a aceptar carga.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    /// <exception cref="ReglaDeNegocioException">Si ya esta en la base.</exception>
    public void RegresarABase()
    {
        if (Estado != EstadoVehiculo.EnRuta)
        {
            throw new ReglaDeNegocioException($"El vehiculo {Placa} ya esta en su base.");
        }

        Estado = EstadoVehiculo.EnBase;
    }

    /// <summary>
    /// Vuelve a cargar un pedido que se descargo durante la ruta (revertir una entrega o una entrega fallida). Es la unica
    /// forma de cargar un vehiculo en ruta y solo la usa la auditoria del reparto. Mismas validaciones de duplicado y peso.
    /// </summary>
    /// <remarks>Tiempo O(n), espacio O(1) amortizado.</remarks>
    internal void CargarPorReversion(Pedido pedido) => CargarSinValidarEstado(pedido);

    /// <summary>Kg cargados actualmente.</summary>    /// <summary>Kg cargados actualmente.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public double CargaActualKg { get; private set; }

    /// <summary>Kg que aun caben (nunca negativo).</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public double CapacidadDisponibleKg => Math.Max(0, CapacidadKg - CargaActualKg);

    /// <summary>Numero de pedidos cargados.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public int CantidadPedidos => _carga.Contar;

    /// <summary>Carga un pedido completo si cabe.</summary>
    /// <remarks>Tiempo O(n) (verifica que el folio no este ya cargado), espacio O(1) amortizado.</remarks>
    /// <param name="pedido">Pedido a cargar.</param>
    /// <exception cref="ArgumentNullException">Si el pedido es <c>null</c>.</exception>
    /// <exception cref="ReglaDeNegocioException">Si el vehiculo esta en ruta, si el pedido ya esta cargado o si excede la capacidad disponible (no se carga).</exception>
    public void Cargar(Pedido pedido)
    {
        ArgumentNullException.ThrowIfNull(pedido);
        if (Estado == EstadoVehiculo.EnRuta)
        {
            throw new ReglaDeNegocioException($"El vehiculo {Placa} esta en ruta: no acepta carga hasta regresar a su base.");
        }

        CargarSinValidarEstado(pedido);
    }

    private void CargarSinValidarEstado(Pedido pedido)
    {
        ArgumentNullException.ThrowIfNull(pedido);
        if (IndiceDe(pedido.Folio) >= 0)
        {
            throw new ReglaDeNegocioException($"El pedido {pedido.Folio} ya esta cargado en el vehiculo {Placa}.");
        }

        if (!Cabe(pedido.PesoTotalKg))
        {
            throw new ReglaDeNegocioException(
                $"El pedido {pedido.Folio} ({Kg(pedido.PesoTotalKg)} kg) excede la capacidad disponible del vehiculo {Placa} ({Kg(CapacidadDisponibleKg)} kg de {Kg(CapacidadKg)}).");
        }

        _carga.Agregar(pedido);
        CargaActualKg += pedido.PesoTotalKg;
    }

    /// <summary>Descarga el pedido con el folio indicado.</summary>
    /// <remarks>
    /// Tiempo O(n) (busqueda + desplazamiento + recalculo de la carga), espacio O(1). La carga se RECALCULA sumando
    /// los pedidos restantes en lugar de restar, para no acumular error de redondeo tras muchas operaciones.
    /// </remarks>
    /// <param name="folio">Folio del pedido.</param>
    /// <returns><c>true</c> si estaba cargado y se descargo.</returns>
    public bool Descargar(long folio)
    {
        int indice = IndiceDe(folio);
        if (indice < 0)
        {
            return false;
        }

        _carga.EliminarEn(indice);
        double suma = 0;
        foreach (Pedido p in _carga)
        {
            suma += p.PesoTotalKg;
        }

        CargaActualKg = suma;
        return true;
    }

    /// <summary>Busca entre la carga el pedido con el folio indicado.</summary>
    /// <remarks>Tiempo O(n), espacio O(1).</remarks>
    /// <param name="folio">Folio del pedido.</param>
    /// <param name="pedido">Pedido cargado; indefinido si devuelve <c>false</c>.</param>
    /// <returns><c>true</c> si esta cargado.</returns>
    public bool IntentarObtenerPedido(long folio, [MaybeNullWhen(false)] out Pedido pedido)
    {
        int indice = IndiceDe(folio);
        pedido = indice >= 0 ? _carga[indice] : null;
        return indice >= 0;
    }

    /// <summary>Indica si el pedido con el folio indicado esta cargado.</summary>
    /// <remarks>Tiempo O(n), espacio O(1).</remarks>
    /// <param name="folio">Folio del pedido.</param>
    /// <returns><c>true</c> si esta cargado.</returns>
    public bool Contiene(long folio) => IndiceDe(folio) >= 0;

    /// <summary>Indica si el peso indicado cabe en la capacidad disponible (con la misma tolerancia que <see cref="Cargar"/>).</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    /// <param name="pesoKg">Peso a cargar.</param>
    /// <returns><c>true</c> si cabe.</returns>
    public bool Cabe(double pesoKg) => CargaActualKg + pesoKg <= CapacidadKg + ToleranciaKg;

    /// <summary>Copia de los pedidos cargados, en orden de carga.</summary>
    /// <remarks>Tiempo O(n), espacio O(n).</remarks>
    /// <returns>Arreglo nuevo.</returns>
    public Pedido[] Pedidos() => _carga.ACopiaArreglo();

    /// <inheritdoc/>
    public override string ToString() =>
        $"Vehiculo {Placa} ({Kg(CargaActualKg)}/{Kg(CapacidadKg)} kg, {CantidadPedidos} pedido(s){(Estado == EstadoVehiculo.EnRuta ? ", en ruta" : string.Empty)})";

    // Busqueda secuencial por folio: -1 es la convencion de "no encontrado" en busquedas por indice.
    private int IndiceDe(long folio)
    {
        for (int i = 0; i < _carga.Contar; i++)
        {
            if (_carga[i].Folio == folio)
            {
                return i;
            }
        }

        return -1;
    }

    private static string Kg(double valor) => valor.ToString("0.##", CultureInfo.InvariantCulture);
}
