using System.Diagnostics.CodeAnalysis;
using Logistica.Dominio.Entidades;
using Logistica.Dominio.Enumeraciones;
using Logistica.Dominio.Excepciones;
using Logistica.Estructuras.Excepciones;
using Logistica.Estructuras.Lineales;
using Logistica.Estructuras.NoLineales.Hash;
using Logistica.Servicios.Ruteo;

namespace Logistica.Servicios.Clientes;

/// <summary>Directorio de clientes: <see cref="TablaHash{TClave, TValor}"/> id -&gt; cliente, mas el orden de alta.</summary>
/// <remarks>
/// <para>Espacio O(n). Las altas, cambios y bajas NO pasan por la auditoria: el directorio es un catalogo, no una
/// operacion del flujo de pedidos, y una baja solo se permite sin pedidos activos, asi que no deja pedidos en proceso
/// sin cliente. Un cambio REEMPLAZA al cliente por uno nuevo con el mismo id (la entidad es inmutable): los pedidos ya
/// registrados conservan el cliente y el domicilio con que se registraron, que son a los que ya se etiquetaron sus
/// paquetes.</para>
/// </remarks>
public sealed class ServicioClientes
{
    private readonly TablaHash<int, Cliente> _porId = new();
    private readonly ArregloDinamico<Cliente> _orden = new();
    private readonly RedLogistica? _red;
    private readonly Func<int, int> _pedidosActivos;
    private int _siguienteId = 1;

    /// <summary>Directorio sin red: solo admite <see cref="Registrar"/> y consultas (cualquier baja se permite).</summary>
    public ServicioClientes()
    {
        _pedidosActivos = _ => 0;
    }

    /// <summary>Directorio con altas y cambios validados contra la red y bajas que respetan los pedidos activos.</summary>
    /// <param name="red">Red: el domicilio debe ser un nodo de tipo Domicilio; de el se toma el codigo postal.</param>
    /// <param name="pedidosActivos">Cuenta los pedidos no terminales (ni Entregado ni Cancelado) de un cliente.</param>
    /// <exception cref="ArgumentNullException">Si algun argumento es <c>null</c>.</exception>
    public ServicioClientes(RedLogistica red, Func<int, int> pedidosActivos)
    {
        _red = red ?? throw new ArgumentNullException(nameof(red));
        _pedidosActivos = pedidosActivos ?? throw new ArgumentNullException(nameof(pedidosActivos));
    }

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
        _siguienteId = Math.Max(_siguienteId, cliente.Id + 1);
    }

    /// <summary>Da de alta un cliente con id consecutivo; el codigo postal se toma del nodo de su domicilio.</summary>
    /// <remarks>Tiempo O(1) promedio, espacio O(1) amortizado.</remarks>
    /// <param name="nombre">Nombre (obligatorio, a lo mas 100 caracteres; se recortan espacios).</param>
    /// <param name="codigoDomicilio">Codigo de un nodo Domicilio de la red.</param>
    /// <returns>El cliente nuevo.</returns>
    /// <exception cref="ArgumentException">Si el nombre es invalido o el nodo no es un domicilio.</exception>
    /// <exception cref="ClaveNoEncontradaException">Si el domicilio no existe en la red.</exception>
    /// <exception cref="InvalidOperationException">Si el directorio se creo sin red.</exception>
    public Cliente Agregar(string nombre, string codigoDomicilio)
    {
        var cliente = Crear(_siguienteId, nombre, codigoDomicilio);
        Registrar(cliente);
        return cliente;
    }

    /// <summary>Cambia el nombre y el domicilio de un cliente (lo reemplaza por uno nuevo con el mismo id y lugar).</summary>
    /// <remarks>Tiempo O(n) (ubicarlo en el orden de alta), espacio O(1).</remarks>
    /// <param name="id">Id del cliente.</param>
    /// <param name="nombre">Nombre nuevo.</param>
    /// <param name="codigoDomicilio">Domicilio nuevo.</param>
    /// <returns>El cliente actualizado.</returns>
    /// <exception cref="ClaveNoEncontradaException">Si el cliente o el domicilio no existen.</exception>
    /// <exception cref="ArgumentException">Si el nombre es invalido o el nodo no es un domicilio.</exception>
    public Cliente Actualizar(int id, string nombre, string codigoDomicilio)
    {
        Obtener(id);
        Cliente nuevo = Crear(id, nombre, codigoDomicilio);
        _porId[id] = nuevo;
        _orden[Indice(id)] = nuevo;
        return nuevo;
    }

    /// <summary>Da de baja un cliente sin pedidos activos.</summary>
    /// <remarks>Tiempo O(n) mas el conteo de pedidos activos; espacio O(1).</remarks>
    /// <param name="id">Id del cliente.</param>
    /// <exception cref="ClaveNoEncontradaException">Si no existe.</exception>
    /// <exception cref="ReglaDeNegocioException">Si tiene pedidos que no estan Entregados ni Cancelados.</exception>
    public void Eliminar(int id)
    {
        Cliente cliente = Obtener(id);
        int activos = _pedidosActivos(id);
        if (activos > 0)
        {
            throw new ReglaDeNegocioException($"El cliente {id} ({cliente.Nombre}) tiene {activos} pedido(s) activo(s): no se puede eliminar.");
        }

        _porId.Eliminar(id);
        _orden.EliminarEn(Indice(id));
    }

    /// <summary>Pedidos activos (ni Entregados ni Cancelados) de un cliente.</summary>
    /// <remarks>Tiempo: el del conteo que recibio el constructor (O(p) sobre las estructuras vivas).</remarks>
    /// <param name="id">Id del cliente.</param>
    /// <returns>El conteo.</returns>
    public int PedidosActivos(int id) => _pedidosActivos(id);

    private Cliente Crear(int id, string nombre, string codigoDomicilio)
    {
        RedLogistica red = _red ?? throw new InvalidOperationException("El directorio se creo sin red: no puede validar domicilios.");
        NodoDistribucion nodo = red.ObtenerNodo(codigoDomicilio ?? throw new ArgumentNullException(nameof(codigoDomicilio)));
        if (nodo.Tipo != TipoNodo.Domicilio)
        {
            throw new ArgumentException($"El domicilio debe ser un nodo de tipo Domicilio; {nodo.Codigo} es {nodo.Tipo}.", "domicilio");
        }

        return new Cliente(id, nombre, nodo.CodigoPostal, nodo.Codigo);
    }

    private int Indice(int id)
    {
        for (int i = 0; i < _orden.Contar; i++)
        {
            if (_orden[i].Id == id)
            {
                return i;
            }
        }

        throw new ClaveNoEncontradaException($"No existe el cliente {id}.");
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
