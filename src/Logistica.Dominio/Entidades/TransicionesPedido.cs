using Logistica.Dominio.Enumeraciones;
using Logistica.Estructuras.Lineales;

namespace Logistica.Dominio.Entidades;

/// <summary>
/// Maquina de estados del pedido representada como MATRIZ DE ADYACENCIA booleana <c>bool[7, 7]</c>:
/// <c>Permitidas[desde, hacia]</c> es <c>true</c> si la transicion es valida. Es literalmente un grafo dirigido
/// de estados; consultar una transicion es O(1).
/// </summary>
/// <remarks>
/// <para>Transiciones permitidas:</para>
/// <list type="bullet">
/// <item>Registrado -&gt; EnColaDespacho | Cancelado</item>
/// <item>EnColaDespacho -&gt; Despachado | Cancelado</item>
/// <item>Despachado -&gt; AsignadoAVehiculo | EnColaDespacho (devolucion a la cola)</item>
/// <item>AsignadoAVehiculo -&gt; EnRuta | Despachado (se descarga del vehiculo)</item>
/// <item>EnRuta -&gt; Entregado | Despachado (entrega fallida: regresa al almacen para reasignarse)</item>
/// <item>Entregado y Cancelado: terminales (sin salidas).</item>
/// </list>
/// <para>Ningun estado transita a si mismo. Espacio O(E^2) con E = 7 estados (49 casillas).</para>
/// </remarks>
public static class TransicionesPedido
{
    /// <summary>Numero de estados (dimension de la matriz).</summary>
    public const int CantidadEstados = 7;

    private static readonly bool[,] Permitidas = CrearMatriz();

    /// <summary>Indica si la transicion <paramref name="desde"/> -&gt; <paramref name="hacia"/> esta permitida.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    /// <param name="desde">Estado actual.</param>
    /// <param name="hacia">Estado deseado.</param>
    /// <returns><c>true</c> si esta permitida.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Si algun estado no es un valor definido.</exception>
    public static bool EsValida(EstadoPedido desde, EstadoPedido hacia) =>
        Permitidas[Indice(desde, nameof(desde)), Indice(hacia, nameof(hacia))];

    /// <summary>Estados a los que se puede pasar desde <paramref name="desde"/>, en orden de su valor numerico.</summary>
    /// <remarks>Tiempo O(E), espacio O(E).</remarks>
    /// <param name="desde">Estado actual.</param>
    /// <returns>Arreglo nuevo (vacio para los estados terminales).</returns>
    public static EstadoPedido[] DestinosPermitidos(EstadoPedido desde)
    {
        int fila = Indice(desde, nameof(desde));
        var destinos = new ArregloDinamico<EstadoPedido>();
        for (int columna = 0; columna < CantidadEstados; columna++)
        {
            if (Permitidas[fila, columna])
            {
                destinos.Agregar((EstadoPedido)columna);
            }
        }

        return destinos.ACopiaArreglo();
    }

    /// <summary>Indica si el estado no tiene transiciones de salida.</summary>
    /// <remarks>Tiempo O(E), espacio O(1).</remarks>
    /// <param name="estado">Estado a consultar.</param>
    /// <returns><c>true</c> para Entregado y Cancelado.</returns>
    public static bool EsTerminal(EstadoPedido estado)
    {
        int fila = Indice(estado, nameof(estado));
        for (int columna = 0; columna < CantidadEstados; columna++)
        {
            if (Permitidas[fila, columna])
            {
                return false;
            }
        }

        return true;
    }

    private static bool[,] CrearMatriz()
    {
        var m = new bool[CantidadEstados, CantidadEstados];
        Permitir(m, EstadoPedido.Registrado, EstadoPedido.EnColaDespacho);
        Permitir(m, EstadoPedido.Registrado, EstadoPedido.Cancelado);
        Permitir(m, EstadoPedido.EnColaDespacho, EstadoPedido.Despachado);
        Permitir(m, EstadoPedido.EnColaDespacho, EstadoPedido.Cancelado);
        Permitir(m, EstadoPedido.Despachado, EstadoPedido.AsignadoAVehiculo);
        Permitir(m, EstadoPedido.Despachado, EstadoPedido.EnColaDespacho);
        Permitir(m, EstadoPedido.AsignadoAVehiculo, EstadoPedido.EnRuta);
        Permitir(m, EstadoPedido.AsignadoAVehiculo, EstadoPedido.Despachado);
        Permitir(m, EstadoPedido.EnRuta, EstadoPedido.Entregado);
        Permitir(m, EstadoPedido.EnRuta, EstadoPedido.Despachado);
        return m;
    }

    private static void Permitir(bool[,] matriz, EstadoPedido desde, EstadoPedido hacia) => matriz[(int)desde, (int)hacia] = true;

    private static int Indice(EstadoPedido estado, string nombre)
    {
        int indice = (int)estado;
        if (indice < 0 || indice >= CantidadEstados)
        {
            throw new ArgumentOutOfRangeException(nombre, estado, "Estado de pedido no definido.");
        }

        return indice;
    }
}
