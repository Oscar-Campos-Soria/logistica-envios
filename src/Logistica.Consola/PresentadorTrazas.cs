using System.Globalization;
using Logistica.Consola.EntradaSalida;
using Logistica.Estructuras.NoLineales.Arboles;
using Logistica.Estructuras.NoLineales.Hash;

namespace Logistica.Consola;

/// <summary>Muestra en la consola las trazas del AVL (rotaciones) y de la tabla hash (colisiones y rehash).</summary>
public static class PresentadorTrazas
{
    /// <summary>Claves de la traza del AVL por defecto: provocan DD, DD y DI.</summary>
    public static readonly int[] ClavesAvlPorDefecto = { 10, 20, 30, 40, 50, 25 };

    /// <summary>Guias de la traza hash: con 8 cubetas, GUIA-000007 dispara el rehash a 16 y GUIA-000010 y GUIA-000011 colisionan.</summary>
    public const int GuiasTrazaHash = 12;

    /// <summary>Cubetas iniciales de la traza hash.</summary>
    public const int CubetasTrazaHash = 8;

    /// <summary>Inserta las claves en un AVL nuevo con traza: tabla de rotaciones y dibujo del arbol final.</summary>
    /// <param name="consola">Consola.</param>
    /// <param name="claves">Claves distintas (a lo mas 31 para el dibujo).</param>
    public static void TrazaAvl(IConsola consola, int[] claves)
    {
        ArgumentNullException.ThrowIfNull(consola);
        var arbol = new ArbolAvl<int, int>();
        PasoTrazaAvl<int>[] pasos = Estructuras.NoLineales.Arboles.TrazaAvl.Insertar(arbol, claves);
        consola.EscribirColor($"Insercion de {string.Join(", ", claves)} en un AVL (fb = altura izquierda - altura derecha):", ColorMensaje.Titulo);
        consola.EscribirLinea(Estructuras.NoLineales.Arboles.TrazaAvl.FormatearTrazaAvl(pasos));
        consola.EscribirLinea();
        consola.EscribirColor($"Arbol final (clave(fb)), altura {arbol.Altura}:", ColorMensaje.Titulo);
        consola.EscribirLinea(DibujoArbol.Dibujar(arbol));
    }

    /// <summary>Traza de insercion de las guias GUIA-000001.. en una tabla de 8 cubetas, explicacion y vista de cubetas.</summary>
    /// <param name="consola">Consola.</param>
    public static void TrazaHash(IConsola consola)
    {
        ArgumentNullException.ThrowIfNull(consola);
        var tabla = new TablaHash<string, string>(CubetasTrazaHash);
        PasoTrazaHash[] pasos = TrazaTablaHash.Insertar(tabla, GuiasDeTraza());
        consola.EscribirColor(
            $"Insercion de {GuiasTrazaHash} guias con FNV-1a en {CubetasTrazaHash} cubetas (indice = dispersion & (m - 1); rehash al superar n/m = 0.75):",
            ColorMensaje.Titulo);
        consola.EscribirLinea(TrazaTablaHash.FormatearTrazaHash(pasos));
        foreach (PasoTrazaHash paso in pasos)
        {
            if (paso.Rehash)
            {
                consola.EscribirLinea(
                    $"  {paso.Clave} disparo el rehash {paso.CubetasAntes} -> {paso.Cubetas}: n/m = {paso.Elementos}/{paso.CubetasAntes} = {Numero(paso.FactorCargaAntes)} > 0.75; todas las claves se reubicaron con la mascara {paso.Cubetas - 1}.");
            }

            if (paso.Colision)
            {
                consola.EscribirLinea($"  {paso.Clave} colisiono en la cubeta {paso.Indice} (m = {paso.Cubetas}): entra al inicio de una cadena que queda con {paso.LongitudCadena} claves.");
            }
        }

        consola.EscribirLinea();
        consola.EscribirLinea(tabla.VisualizarCubetas());
    }

    /// <summary>GUIA-000001 a GUIA-000012: las guias de la traza hash.</summary>
    /// <returns>Arreglo nuevo.</returns>
    public static string[] GuiasDeTraza()
    {
        var guias = new string[GuiasTrazaHash];
        for (int i = 0; i < guias.Length; i++)
        {
            guias[i] = $"GUIA-{i + 1:D6}";
        }

        return guias;
    }

    private static string Numero(double valor) => valor.ToString("0.###", CultureInfo.InvariantCulture);
}
