using Logistica.Dominio.Entidades;
using Logistica.Dominio.Enumeraciones;
using Logistica.Servicios.Comun;
using Logistica.Servicios.Ruteo;

namespace Logistica.Servicios.Simulacion;

/// <summary>
/// Generador DETERMINISTA (con semilla) de datos ficticios para la demostracion, las pruebas y el benchmark:
/// clientes ligados a los domicilios de la red, paquetes con guias consecutivas y pedidos de 1 a 3 paquetes.
/// </summary>
/// <remarks>
/// <para>Reglas: pesos entre <see cref="PesoMinimoKg"/> y <see cref="PesoMaximoKg"/> (redondeados a 0.1 kg);
/// <see cref="ProbabilidadExpress"/> de paquetes Express; codigo postal = el del domicilio del cliente; fechas de
/// registro estrictamente crecientes a partir del reloj inyectado (si el reloj no avanzo, se suma 1 segundo).</para>
/// <para>Folios, guias e ids de cliente son consecutivos y nunca se repiten dentro de una misma instancia, aunque se
/// mezclen pedidos generados y pedidos capturados a mano (<see cref="CrearPedido"/>).</para>
/// </remarks>
public sealed class GeneradorDatos
{
    /// <summary>Peso minimo generado, en kg.</summary>
    public const double PesoMinimoKg = 0.5;

    /// <summary>Peso maximo generado, en kg.</summary>
    public const double PesoMaximoKg = 40;

    /// <summary>Proporcion de paquetes Express.</summary>
    public const double ProbabilidadExpress = 0.30;

    private readonly Random _azar;
    private readonly IReloj _reloj;
    private readonly NodoDistribucion[] _domicilios;
    private long _siguienteFolio = 1;
    private long _siguienteGuia = 1;
    private int _siguienteCliente = 1;
    private DateTime _ultimaFecha;

    /// <summary>Crea el generador. Los domicilios son los de <see cref="RedEjemplo"/> excepto el inaccesible (DOM-01..DOM-11).</summary>
    /// <param name="semilla">Semilla: la misma semilla produce exactamente los mismos datos.</param>
    /// <param name="reloj">Reloj para las fechas de registro.</param>
    /// <exception cref="ArgumentNullException">Si el reloj es <c>null</c>.</exception>
    public GeneradorDatos(int semilla, IReloj reloj)
    {
        _reloj = reloj ?? throw new ArgumentNullException(nameof(reloj));
        _azar = new Random(semilla);
        NodoDistribucion[] nodos = RedEjemplo.Crear().Nodos();
        int cuantos = 0;
        foreach (NodoDistribucion nodo in nodos)
        {
            if (nodo.Tipo == TipoNodo.Domicilio && nodo.Codigo != RedEjemplo.DomicilioInaccesible)
            {
                cuantos++;
            }
        }

        _domicilios = new NodoDistribucion[cuantos];
        int k = 0;
        foreach (NodoDistribucion nodo in nodos)
        {
            if (nodo.Tipo == TipoNodo.Domicilio && nodo.Codigo != RedEjemplo.DomicilioInaccesible)
            {
                _domicilios[k++] = nodo;
            }
        }
    }

    /// <summary>Genera clientes repartidos en orden entre DOM-01..DOM-11 (el cliente i vive en el domicilio i mod 11).</summary>
    /// <remarks>Tiempo O(n), espacio O(n).</remarks>
    /// <param name="cantidad">Numero de clientes; mayor o igual a 0.</param>
    /// <returns>Arreglo nuevo.</returns>
    public Cliente[] GenerarClientes(int cantidad)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(cantidad);
        var clientes = new Cliente[cantidad];
        for (int i = 0; i < cantidad; i++)
        {
            int id = _siguienteCliente++;
            NodoDistribucion domicilio = _domicilios[(id - 1) % _domicilios.Length];
            clientes[i] = new Cliente(id, $"Cliente {id:D4}", domicilio.CodigoPostal, domicilio.Codigo);
        }

        return clientes;
    }

    /// <summary>Genera un pedido de 1 a 3 paquetes para el cliente dado.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    /// <param name="cliente">Cliente destinatario.</param>
    /// <returns>Pedido nuevo en estado Registrado.</returns>
    /// <exception cref="ArgumentNullException">Si el cliente es <c>null</c>.</exception>
    public Pedido GenerarPedido(Cliente cliente)
    {
        ArgumentNullException.ThrowIfNull(cliente);
        var paquetes = new Paquete[_azar.Next(1, 4)];
        for (int i = 0; i < paquetes.Length; i++)
        {
            paquetes[i] = NuevoPaquete(PesoAleatorio(), PrioridadAleatoria(), cliente.CodigoPostal, cliente.Id);
        }

        return new Pedido(_siguienteFolio++, cliente, paquetes, SiguienteFecha());
    }

    /// <summary>Genera pedidos para clientes elegidos al azar.</summary>
    /// <remarks>Tiempo O(n), espacio O(n).</remarks>
    /// <param name="cantidad">Numero de pedidos; mayor o igual a 0.</param>
    /// <param name="clientes">Clientes posibles (al menos uno si la cantidad es positiva).</param>
    /// <returns>Arreglo nuevo, en orden de fecha de registro.</returns>
    /// <exception cref="ArgumentNullException">Si los clientes son <c>null</c>.</exception>
    /// <exception cref="ArgumentException">Si se piden pedidos sin clientes.</exception>
    public Pedido[] GenerarPedidos(int cantidad, Cliente[] clientes)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(cantidad);
        ArgumentNullException.ThrowIfNull(clientes);
        if (cantidad > 0 && clientes.Length == 0)
        {
            throw new ArgumentException("Se necesita al menos un cliente para generar pedidos.", nameof(clientes));
        }

        var pedidos = new Pedido[cantidad];
        for (int i = 0; i < cantidad; i++)
        {
            pedidos[i] = GenerarPedido(clientes[_azar.Next(clientes.Length)]);
        }

        return pedidos;
    }

    /// <summary>Crea un pedido capturado a mano, con folio y guias del mismo consecutivo que los generados.</summary>
    /// <remarks>Tiempo O(k), espacio O(k).</remarks>
    /// <param name="cliente">Cliente destinatario.</param>
    /// <param name="pesosKg">Peso de cada paquete.</param>
    /// <param name="prioridades">Prioridad de cada paquete (misma longitud que los pesos).</param>
    /// <returns>Pedido nuevo en estado Registrado.</returns>
    /// <exception cref="ArgumentNullException">Si algun argumento es <c>null</c>.</exception>
    /// <exception cref="ArgumentException">Si los arreglos no tienen la misma longitud o los datos del paquete son invalidos.</exception>
    public Pedido CrearPedido(Cliente cliente, double[] pesosKg, Prioridad[] prioridades)
    {
        ArgumentNullException.ThrowIfNull(cliente);
        ArgumentNullException.ThrowIfNull(pesosKg);
        ArgumentNullException.ThrowIfNull(prioridades);
        if (pesosKg.Length != prioridades.Length)
        {
            throw new ArgumentException("Debe haber una prioridad por cada peso.", nameof(prioridades));
        }

        var paquetes = new Paquete[pesosKg.Length];
        for (int i = 0; i < paquetes.Length; i++)
        {
            paquetes[i] = NuevoPaquete(pesosKg[i], prioridades[i], cliente.CodigoPostal, cliente.Id);
        }

        return new Pedido(_siguienteFolio++, cliente, paquetes, SiguienteFecha());
    }

    /// <summary>Genera un lote de paquetes sueltos (para ordenar o para el benchmark).</summary>
    /// <remarks>Tiempo O(n), espacio O(n).</remarks>
    /// <param name="cantidad">Numero de paquetes; mayor o igual a 0.</param>
    /// <returns>Arreglo nuevo con guias consecutivas.</returns>
    public Paquete[] GenerarLote(int cantidad)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(cantidad);
        var lote = new Paquete[cantidad];
        for (int i = 0; i < cantidad; i++)
        {
            NodoDistribucion domicilio = _domicilios[_azar.Next(_domicilios.Length)];
            lote[i] = NuevoPaquete(PesoAleatorio(), PrioridadAleatoria(), domicilio.CodigoPostal, 1);
        }

        return lote;
    }

    private Paquete NuevoPaquete(double pesoKg, Prioridad prioridad, string codigoPostal, int clienteId) =>
        new($"GUIA-{_siguienteGuia++:D6}", pesoKg, codigoPostal, prioridad, clienteId);

    private double PesoAleatorio() => Math.Round(PesoMinimoKg + (_azar.NextDouble() * (PesoMaximoKg - PesoMinimoKg)), 1);

    private Prioridad PrioridadAleatoria() => _azar.NextDouble() < ProbabilidadExpress ? Prioridad.Express : Prioridad.Estandar;

    private DateTime SiguienteFecha()
    {
        DateTime ahora = _reloj.Ahora;
        _ultimaFecha = _ultimaFecha != default && ahora <= _ultimaFecha ? _ultimaFecha.AddSeconds(1) : ahora;
        return _ultimaFecha;
    }
}
