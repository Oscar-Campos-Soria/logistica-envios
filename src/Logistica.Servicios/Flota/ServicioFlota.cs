using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;
using Logistica.Dominio.Entidades;
using Logistica.Dominio.Enumeraciones;
using Logistica.Dominio.Excepciones;
using Logistica.Estructuras.Excepciones;
using Logistica.Estructuras.Lineales;
using Logistica.Estructuras.NoLineales.Hash;
using Logistica.Servicios.Ruteo;

namespace Logistica.Servicios.Flota;

/// <summary>
/// Flota de vehiculos: altas, bajas y consultas. Es la UNICA fuente de la flota: la asignacion de carga y el reparto la
/// consultan en cada operacion, asi que un vehiculo agregado recibe carga en la siguiente asignacion y uno eliminado deja
/// de recibirla.
/// </summary>
/// <remarks>
/// <para>Las altas y bajas NO pasan por la auditoria: la flota es un catalogo, no una operacion del flujo de pedidos.
/// Una baja solo se permite con el vehiculo en base y sin carga, asi que no deja pedidos huerfanos ni recorridos
/// abiertos que una reversion tendria que reconstruir; deshacer una alta seria simplemente darla de baja.</para>
/// <para>Indice <see cref="TablaHash{TClave, TValor}"/> placa -&gt; vehiculo (busqueda O(1) promedio) y un
/// <see cref="ArregloDinamico{T}"/> con el orden de alta (el orden de desempate de la asignacion). Espacio O(v).</para>
/// </remarks>
public sealed class ServicioFlota
{
    private static readonly Regex FormatoPlaca = new("^[A-Z]{2,4}-[0-9]{2,4}$", RegexOptions.CultureInvariant);

    private readonly TablaHash<string, Vehiculo> _porPlaca = new();
    private readonly ArregloDinamico<Vehiculo> _orden = new();
    private readonly RedLogistica? _red;

    /// <summary>Crea la flota con los vehiculos iniciales (en ese orden).</summary>
    /// <remarks>Tiempo O(v), espacio O(v).</remarks>
    /// <param name="iniciales">Vehiculos iniciales.</param>
    /// <param name="red">Red para validar la base de los vehiculos que se agreguen; <c>null</c> si no se agregaran.</param>
    /// <exception cref="ArgumentNullException">Si el arreglo o algun vehiculo es <c>null</c>.</exception>
    /// <exception cref="ArgumentException">Si hay placas repetidas.</exception>
    public ServicioFlota(Vehiculo[] iniciales, RedLogistica? red = null)
    {
        ArgumentNullException.ThrowIfNull(iniciales);
        _red = red;
        for (int i = 0; i < iniciales.Length; i++)
        {
            Vehiculo vehiculo = iniciales[i] ?? throw new ArgumentNullException("flota", $"El vehiculo {i} es null.");
            if (_porPlaca.Contiene(Clave(vehiculo.Placa)))
            {
                throw new ArgumentException($"La placa {vehiculo.Placa} esta repetida en la flota.", "flota");
            }

            Insertar(vehiculo);
        }
    }

    /// <summary>Numero de vehiculos.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public int Contar => _orden.Contar;

    /// <summary>Vehiculos en orden de alta (copia).</summary>
    /// <remarks>Tiempo O(v), espacio O(v).</remarks>
    /// <returns>Arreglo nuevo.</returns>
    public Vehiculo[] Vehiculos() => _orden.ACopiaArreglo();

    /// <summary>Vehiculo con la placa dada.</summary>
    /// <remarks>Tiempo O(1) promedio, espacio O(1).</remarks>
    /// <param name="placa">Placa.</param>
    /// <returns>El vehiculo.</returns>
    /// <exception cref="ClaveNoEncontradaException">Si no existe.</exception>
    public Vehiculo Obtener(string placa) =>
        IntentarObtener(placa, out Vehiculo? vehiculo)
            ? vehiculo
            : throw new ClaveNoEncontradaException($"No hay ningun vehiculo con la placa {placa} en la flota.");

    /// <summary>Busca un vehiculo por placa (sin distinguir mayusculas ni espacios alrededor).</summary>
    /// <remarks>Tiempo O(1) promedio, espacio O(1).</remarks>
    /// <param name="placa">Placa.</param>
    /// <param name="vehiculo">El vehiculo si existe.</param>
    /// <returns><c>true</c> si existe.</returns>
    public bool IntentarObtener(string? placa, [MaybeNullWhen(false)] out Vehiculo vehiculo)
    {
        vehiculo = null;
        return placa is not null && _porPlaca.IntentarObtener(Clave(placa), out vehiculo);
    }

    /// <summary>Da de alta un vehiculo en base en un almacen de la red.</summary>
    /// <remarks>Tiempo O(1) amortizado, espacio O(1).</remarks>
    /// <param name="placa">Placa: 2 a 4 letras, guion y 2 a 4 digitos (se normaliza a mayusculas).</param>
    /// <param name="capacidadKg">Capacidad en kg (mayor que 0).</param>
    /// <param name="codigoBase">Codigo de un almacen central de la red.</param>
    /// <returns>El vehiculo nuevo.</returns>
    /// <exception cref="ArgumentException">Si la placa tiene un formato invalido o la base no es un almacen.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Si la capacidad no es positiva.</exception>
    /// <exception cref="ClaveDuplicadaException">Si la placa ya existe.</exception>
    /// <exception cref="ClaveNoEncontradaException">Si la base no existe en la red.</exception>
    /// <exception cref="InvalidOperationException">Si la flota se creo sin red.</exception>
    public Vehiculo Agregar(string placa, double capacidadKg, string codigoBase)
    {
        string normalizada = (placa ?? string.Empty).Trim().ToUpperInvariant();
        if (!FormatoPlaca.IsMatch(normalizada))
        {
            throw new ArgumentException($"La placa '{placa}' no tiene un formato valido (por ejemplo VAN-150: 2 a 4 letras, guion y 2 a 4 digitos).", nameof(placa));
        }

        if (_porPlaca.Contiene(normalizada))
        {
            throw new ClaveDuplicadaException($"Ya existe un vehiculo con la placa {normalizada}.");
        }

        RedLogistica red = _red ?? throw new InvalidOperationException("La flota se creo sin red: no puede validar la base de un vehiculo nuevo.");
        NodoDistribucion nodoBase = red.ObtenerNodo(codigoBase ?? throw new ArgumentNullException(nameof(codigoBase)));
        if (nodoBase.Tipo != TipoNodo.AlmacenCentral)
        {
            throw new ArgumentException($"La base debe ser un almacen central; {nodoBase.Codigo} es {nodoBase.Tipo}.", "base");
        }

        var vehiculo = new Vehiculo(normalizada, capacidadKg, nodoBase.Codigo);
        Insertar(vehiculo);
        return vehiculo;
    }

    /// <summary>Da de baja un vehiculo que esta en base y sin carga.</summary>
    /// <remarks>Tiempo O(v) (quitarlo del orden de alta), espacio O(1).</remarks>
    /// <param name="placa">Placa.</param>
    /// <returns>El vehiculo eliminado.</returns>
    /// <exception cref="ClaveNoEncontradaException">Si no existe.</exception>
    /// <exception cref="ReglaDeNegocioException">Si esta en ruta o tiene carga.</exception>
    public Vehiculo Eliminar(string placa)
    {
        Vehiculo vehiculo = Obtener(placa);
        if (vehiculo.Estado == EstadoVehiculo.EnRuta || vehiculo.CantidadPedidos > 0)
        {
            throw new ReglaDeNegocioException(
                $"El vehiculo {vehiculo.Placa} no se puede eliminar: {(vehiculo.Estado == EstadoVehiculo.EnRuta ? "esta en ruta" : $"lleva {vehiculo.CantidadPedidos} pedido(s)")}.");
        }

        _porPlaca.Eliminar(Clave(vehiculo.Placa));
        for (int i = 0; i < _orden.Contar; i++)
        {
            if (ReferenceEquals(_orden[i], vehiculo))
            {
                _orden.EliminarEn(i);
                break;
            }
        }

        return vehiculo;
    }

    private static string Clave(string placa) => placa.Trim().ToUpperInvariant();

    private void Insertar(Vehiculo vehiculo)
    {
        _porPlaca.Agregar(Clave(vehiculo.Placa), vehiculo);
        _orden.Agregar(vehiculo);
    }
}
