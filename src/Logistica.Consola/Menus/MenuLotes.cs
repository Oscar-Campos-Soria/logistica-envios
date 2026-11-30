using System.Diagnostics;
using Logistica.Consola.EntradaSalida;
using Logistica.Dominio.Entidades;
using Logistica.Servicios.Lotes;

namespace Logistica.Consola.Menus;

/// <summary>Ordenamiento de lotes de paquetes generados.</summary>
public sealed class MenuLotes : MenuBase
{
    /// <summary>Paquetes que se muestran del lote ordenado.</summary>
    public const int PaquetesAMostrar = 15;

    /// <summary>Tamano maximo de lote.</summary>
    public const int TamanoMaximo = 1_000_000;

    /// <summary>Crea el menu.</summary>
    /// <param name="contexto">Servicios.</param>
    /// <param name="consola">Consola.</param>
    /// <param name="lector">Lector.</param>
    public MenuLotes(ContextoAplicacion contexto, IConsola consola, LectorEntrada lector)
        : base(contexto, consola, lector)
    {
    }

    /// <inheritdoc/>
    public override string Titulo => "Ordenar lote de paquetes";

    /// <inheritdoc/>
    protected override (string Texto, Action Accion)[] Opciones() => new (string, Action)[]
    {
        ("Generar y ordenar un lote", Ordenar),
    };

    private void Ordenar()
    {
        CriterioOrden criterio = Lector.LeerEnum<CriterioOrden>("Criterio:");
        AlgoritmoOrden algoritmo = Lector.LeerEnum<AlgoritmoOrden>("Algoritmo:");
        bool descendente = Lector.LeerSiNo("Orden descendente");
        int tamano = Lector.LeerEntero("Tamano del lote", 1, TamanoMaximo);

        Paquete[] lote = Contexto.Generador.GenerarLote(tamano);
        long inicio = Stopwatch.GetTimestamp();
        Paquete[] ordenado = ServicioOrdenamientoLotes.Ordenar(lote, criterio, algoritmo, descendente);
        long fin = Stopwatch.GetTimestamp();

        Consola.EscribirColor(
            $"{tamano} paquetes ordenados por {criterio} ({(descendente ? "descendente" : "ascendente")}) con {algoritmo} en {Formato.Milisegundos(inicio, fin)}.",
            ColorMensaje.Exito);
        Presentador.PrimerosPaquetes(Consola, ordenado, PaquetesAMostrar);
    }
}
