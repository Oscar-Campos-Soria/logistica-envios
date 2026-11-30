using Logistica.Dominio.Entidades;
using Logistica.Dominio.Enumeraciones;

namespace Logistica.Servicios.Ruteo;

/// <summary>
/// Red FICTICIA de demostracion (nombres genericos, sin datos reales): 2 almacenes centrales, 4 centros de acopio y
/// 12 domicilios, con calles de doble sentido y algunas de un solo sentido (distancias de 0.5 a 25 km).
/// </summary>
/// <remarks>
/// <para>Estructura: los almacenes se unen entre si y con los centros de acopio; cada centro atiende a 2 o 3
/// domicilios; hay atajos de un solo sentido (ACO-01 -&gt; ACO-04, DOM-03 -&gt; DOM-04, DOM-10 -&gt; DOM-11 -&gt; ACO-04).</para>
/// <para>CASO DE BORDE: DOM-12 es INACCESIBLE. Solo tiene una calle de SALIDA (DOM-12 -&gt; DOM-11) y ninguna de
/// entrada, asi que ningun nodo puede llegar a el: el grafo no es fuertemente conexo y Dijkstra lo reporta inalcanzable.</para>
/// </remarks>
public static class RedEjemplo
{
    /// <summary>Codigos de los 6 nodos que no son domicilios (almacenes y centros de acopio).</summary>
    public static readonly string[] CodigosNoDomicilio = { "ALM-01", "ALM-02", "ACO-01", "ACO-02", "ACO-03", "ACO-04" };

    /// <summary>Codigo del domicilio inaccesible.</summary>
    public const string DomicilioInaccesible = "DOM-12";

    /// <summary>Construye una red nueva (cada llamada devuelve una instancia independiente).</summary>
    /// <returns>La red de ejemplo con 18 nodos.</returns>
    public static RedLogistica Crear() => new(Nodos(), Conexiones());

    /// <summary>Los 18 nodos: 2 almacenes, 4 centros de acopio y 12 domicilios.</summary>
    private static NodoDistribucion[] Nodos() =>
        new NodoDistribucion[]
        {
            new("ALM-01", "Almacen Central Norte", TipoNodo.AlmacenCentral, "25700"),
            new("ALM-02", "Almacen Central Sur", TipoNodo.AlmacenCentral, "25790"),
            new("ACO-01", "Acopio Zona Centro", TipoNodo.CentroAcopio, "25710"),
            new("ACO-02", "Acopio Colonia Norte", TipoNodo.CentroAcopio, "25720"),
            new("ACO-03", "Acopio Zona Industrial", TipoNodo.CentroAcopio, "25730"),
            new("ACO-04", "Acopio Colonia Sur", TipoNodo.CentroAcopio, "25740"),
            new("DOM-01", "Domicilio Centro 1", TipoNodo.Domicilio, "25711"),
            new("DOM-02", "Domicilio Centro 2", TipoNodo.Domicilio, "25712"),
            new("DOM-03", "Domicilio Norte 1", TipoNodo.Domicilio, "25721"),
            new("DOM-04", "Domicilio Norte 2", TipoNodo.Domicilio, "25722"),
            new("DOM-05", "Domicilio Industrial 1", TipoNodo.Domicilio, "25731"),
            new("DOM-06", "Domicilio Industrial 2", TipoNodo.Domicilio, "25732"),
            new("DOM-07", "Domicilio Industrial 3", TipoNodo.Domicilio, "25733"),
            new("DOM-08", "Domicilio Sur 1", TipoNodo.Domicilio, "25741"),
            new("DOM-09", "Domicilio Sur 2", TipoNodo.Domicilio, "25742"),
            new("DOM-10", "Domicilio Sur 3", TipoNodo.Domicilio, "25743"),
            new("DOM-11", "Domicilio Sur 4", TipoNodo.Domicilio, "25744"),
            new("DOM-12", "Domicilio Periferia (sin acceso)", TipoNodo.Domicilio, "25750"),
        };

    /// <summary>Calles: troncales de doble sentido, ultima milla y atajos de un solo sentido.</summary>
    private static ConexionVial[] Conexiones() =>
        new ConexionVial[]
        {
            // Troncales entre almacenes y centros de acopio (doble sentido)
            new("ALM-01", "ALM-02", 25.0, dobleSentido: true),
            new("ALM-01", "ACO-01", 8.5, dobleSentido: true),
            new("ALM-01", "ACO-02", 12.0, dobleSentido: true),
            new("ALM-02", "ACO-03", 9.0, dobleSentido: true),
            new("ALM-02", "ACO-04", 11.5, dobleSentido: true),
            new("ACO-01", "ACO-02", 6.0, dobleSentido: true),
            new("ACO-02", "ACO-03", 7.5, dobleSentido: true),
            new("ACO-03", "ACO-04", 5.0, dobleSentido: true),
            new("ACO-01", "ACO-04", 18.0, dobleSentido: false),   // libramiento de un solo sentido

            // Ultima milla
            new("ACO-01", "DOM-01", 2.0, dobleSentido: true),
            new("ACO-01", "DOM-02", 3.5, dobleSentido: true),
            new("DOM-01", "DOM-02", 1.2, dobleSentido: true),
            new("ACO-02", "DOM-03", 2.8, dobleSentido: true),
            new("ACO-02", "DOM-04", 4.1, dobleSentido: true),
            new("DOM-03", "DOM-04", 1.0, dobleSentido: false),   // calle de un solo sentido
            new("ACO-03", "DOM-05", 3.0, dobleSentido: true),
            new("ACO-03", "DOM-06", 2.2, dobleSentido: true),
            new("DOM-05", "DOM-07", 1.5, dobleSentido: true),
            new("ALM-02", "DOM-07", 14.0, dobleSentido: true),   // acceso alterno largo
            new("ACO-04", "DOM-08", 2.6, dobleSentido: true),
            new("ACO-04", "DOM-09", 3.3, dobleSentido: true),
            new("DOM-08", "DOM-10", 0.5, dobleSentido: true),
            new("DOM-10", "DOM-11", 0.8, dobleSentido: false),   // circuito de un solo sentido
            new("DOM-11", "ACO-04", 1.9, dobleSentido: false),
            new("DOM-12", "DOM-11", 2.0, dobleSentido: false),   // DOM-12 solo tiene SALIDA: es inaccesible
        };
}
