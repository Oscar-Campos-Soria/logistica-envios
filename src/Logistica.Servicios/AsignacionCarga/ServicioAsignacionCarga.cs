using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Logistica.Dominio.Entidades;
using Logistica.Dominio.Enumeraciones;
using Logistica.Estructuras.Excepciones;
using Logistica.Estructuras.Lineales;
using Logistica.Estructuras.NoLineales.Hash;
using Logistica.Servicios.Auditoria;
using Logistica.Servicios.Despacho;
using Logistica.Servicios.Flota;

namespace Logistica.Servicios.AsignacionCarga;

/// <summary>
/// Asigna a los vehiculos de la flota, PRIMERO los pedidos ya despachados que esperan carga (salieron antes del monticulo,
/// asi que eran los mas urgentes) y DESPUES los de la cola de despacho, en orden de prioridad, con la heuristica
/// BEST-FIT (el vehiculo con MENOR capacidad disponible donde todavia quepa). Cada asignacion es una
/// <see cref="OperacionAsignarAVehiculo"/> ejecutada por la <see cref="ServicioAuditoria"/>, asi que se puede deshacer.
/// </summary>
/// <remarks>
/// <para><b>Best-fit.</b> Llenar primero el vehiculo mas ajustado deja libres los huecos grandes para pedidos grandes
/// que lleguen despues (first-fit tomaria el primero de la lista y fragmentaria la capacidad). A igual capacidad
/// disponible gana el que aparece primero en la flota.</para>
/// <para>Solo participan los vehiculos <see cref="EstadoVehiculo.EnBase"/>: uno en ruta no acepta carga hasta regresar.</para>
/// <para><b>Regla 1, no adelantar:</b> si el pedido del FRENTE no cabe ahora en ningun vehiculo (pero si cabria en uno
/// vacio), la corrida se DETIENE y el pedido se queda al frente de la cola. Seguir con los siguientes permitiria que
/// un Estandar ligero ocupara el lugar de un Express pesado.</para>
/// <para><b>Regla 2, nunca cabra:</b> si el pedido pesa mas que la capacidad TOTAL del vehiculo mas grande, esperar no
/// sirve (bloquearia la cola para siempre): se RECHAZA cancelandolo con una <see cref="OperacionCancelarPedido"/>
/// (tambien revertible) y la corrida continua.</para>
/// <para>Complejidad de <see cref="AsignarPendientes"/>: O(p · (f + log n + m)) con p = pedidos procesados,
/// f = vehiculos, n = pedidos en la cola y m = pedidos por vehiculo; espacio O(p).</para>
/// </remarks>
public sealed class ServicioAsignacionCarga
{
    private const string HistorialLleno = "El historial de la auditoria esta lleno.";

    private readonly ServicioDespacho _despacho;
    private readonly ServicioAuditoria _auditoria;
    private readonly ServicioFlota _flota;

    /// <summary>Crea el servicio sobre una flota fija (se copia en un <see cref="ServicioFlota"/> propio).</summary>
    /// <param name="despacho">Servicio de despacho con la cola de prioridad.</param>
    /// <param name="flota">Vehiculos disponibles (puede estar vacia). El arreglo se copia.</param>
    /// <param name="auditoria">Auditoria que registra cada asignacion.</param>
    /// <exception cref="ArgumentNullException">Si algun argumento o vehiculo es <c>null</c>.</exception>
    /// <exception cref="ArgumentException">Si hay placas repetidas en la flota.</exception>
    public ServicioAsignacionCarga(ServicioDespacho despacho, Vehiculo[] flota, ServicioAuditoria auditoria)
        : this(despacho, new ServicioFlota(flota ?? throw new ArgumentNullException(nameof(flota))), auditoria)
    {
    }

    /// <summary>
    /// Crea el servicio sobre la flota compartida: cada asignacion consulta los vehiculos vigentes, asi que ve las altas
    /// y bajas hechas despues de crearlo.
    /// </summary>
    /// <param name="despacho">Servicio de despacho con la cola de prioridad.</param>
    /// <param name="flota">Flota compartida.</param>
    /// <param name="auditoria">Auditoria que registra cada asignacion.</param>
    /// <exception cref="ArgumentNullException">Si algun argumento es <c>null</c>.</exception>
    public ServicioAsignacionCarga(ServicioDespacho despacho, ServicioFlota flota, ServicioAuditoria auditoria)
    {
        _despacho = despacho ?? throw new ArgumentNullException(nameof(despacho));
        _auditoria = auditoria ?? throw new ArgumentNullException(nameof(auditoria));
        _flota = flota ?? throw new ArgumentNullException(nameof(flota));
    }

    /// <summary>Capacidad del vehiculo mas grande de la flota (0 si esta vacia).</summary>
    public double CapacidadMaximaFlotaKg => CapacidadMaxima(_flota.Vehiculos());

    /// <summary>Copia de la flota.</summary>
    /// <returns>Arreglo nuevo con los vehiculos.</returns>
    public Vehiculo[] Flota() => _flota.Vehiculos();

    /// <summary>
    /// Consume la cola de despacho en orden de prioridad asignando cada pedido con best-fit, hasta vaciarla o hasta que
    /// el pedido del frente no quepa ahora en ningun vehiculo (ver reglas en la documentacion de la clase).
    /// </summary>
    /// <returns>Asignaciones, rechazos y motivo de detencion.</returns>
    public ResultadoAsignacion AsignarPendientes()
    {
        var asignaciones = new ArregloDinamico<AsignacionPedido>();
        var rechazados = new ArregloDinamico<PedidoRechazado>();
        while (IntentarVerSiguiente(out Pedido? pedido, out OrigenAsignacion origen))
        {
            Vehiculo[] flota = _flota.Vehiculos();
            if (flota.Length == 0)
            {
                return Resultado(MotivoDetencion.SinVehiculos, pedido.Folio, "No hay vehiculos en la flota.");
            }

            bool excede = ExcedeLaFlota(pedido, flota, rechazados, out bool historialLleno);
            Vehiculo? vehiculo = excede ? null : MejorAjuste(flota, pedido.PesoTotalKg);
            if (historialLleno || (vehiculo is not null && !IntentarEjecutar(new OperacionAsignarAVehiculo(_despacho, vehiculo, pedido, origen))))
            {
                return Resultado(MotivoDetencion.HistorialAuditoriaLleno, pedido.Folio, HistorialLleno);
            }

            if (excede)
            {
                continue; // rechazado por peso: se sigue con el siguiente
            }

            if (vehiculo is null)
            {
                return Resultado(MotivoDetencion.NoCabeEnNingunVehiculo, pedido.Folio, DescribirSinLugar(pedido));
            }

            asignaciones.Agregar(new AsignacionPedido(pedido.Folio, vehiculo.Placa, pedido.PesoTotalKg, origen));
        }

        return Resultado(MotivoDetencion.ColaVacia, null, "Se procesaron todos los pedidos de la cola.");

        ResultadoAsignacion Resultado(MotivoDetencion motivo, long? folio, string descripcion) =>
            new(asignaciones.ACopiaArreglo(), rechazados.ACopiaArreglo(), motivo, folio, descripcion);
    }

    private static string DescribirSinLugar(Pedido pedido) =>
        $"El pedido {pedido.Folio} ({pedido.Prioridad}, {Kg(pedido.PesoTotalKg)} kg) no cabe ahora en ningun vehiculo; se queda al frente para no ser adelantado.";

    /// <summary>
    /// Siguiente pedido a asignar SIN sacarlo: primero los ya despachados pendientes de carga (salieron antes del
    /// monticulo: eran los mas urgentes) y luego el frente de la cola de despacho. O(1) amortizado.
    /// </summary>
    private bool IntentarVerSiguiente([NotNullWhen(true)] out Pedido? pedido, out OrigenAsignacion origen)
    {
        origen = OrigenAsignacion.PendientesDeCarga;
        if (_despacho.IntentarVerSiguienteDeCarga(out pedido))
        {
            return true;
        }

        origen = OrigenAsignacion.ColaDespacho;
        return _despacho.IntentarVerSiguiente(out pedido);
    }

    /// <summary>
    /// Cancela (con auditoria) un pedido que pesa mas que el vehiculo mas grande y lo anota en <paramref name="rechazados"/>.
    /// <c>false</c> si el historial de la auditoria esta lleno (no se cancelo).
    /// </summary>
    /// <summary>
    /// Si el pedido pesa mas que el vehiculo mas grande, lo rechaza (cancelacion por la auditoria) y devuelve <c>true</c>;
    /// <paramref name="historialLleno"/> indica que el rechazo no se pudo registrar.
    /// </summary>
    private bool ExcedeLaFlota(Pedido pedido, Vehiculo[] flota, ArregloDinamico<PedidoRechazado> rechazados, out bool historialLleno)
    {
        double capacidadMaxima = CapacidadMaxima(flota);
        historialLleno = false;
        if (pedido.PesoTotalKg <= capacidadMaxima + Vehiculo.ToleranciaKg)
        {
            return false;
        }

        historialLleno = !IntentarRechazarPorPeso(pedido, capacidadMaxima, rechazados);
        return true;
    }

    private bool IntentarRechazarPorPeso(Pedido pedido, double capacidadMaxima, ArregloDinamico<PedidoRechazado> rechazados)
    {
        string motivo = $"Pesa {Kg(pedido.PesoTotalKg)} kg y el vehiculo mas grande carga {Kg(capacidadMaxima)} kg: nunca cabra.";
        if (!IntentarEjecutar(new OperacionCancelarPedido(_despacho, pedido.Folio)))
        {
            return false;
        }

        rechazados.Agregar(new PedidoRechazado(pedido.Folio, pedido.PesoTotalKg, motivo));
        return true;
    }

    /// <summary>
    /// Best-fit: vehiculo EN BASE con menor capacidad disponible donde el peso todavia cabe; <c>null</c> si en ninguno.
    /// Los vehiculos en ruta no aceptan carga y se ignoran.
    /// </summary>
    /// <remarks>Tiempo O(f), espacio O(1).</remarks>
    private static double CapacidadMaxima(Vehiculo[] flota)
    {
        double maxima = 0;
        foreach (Vehiculo vehiculo in flota)
        {
            maxima = Math.Max(maxima, vehiculo.CapacidadKg);
        }

        return maxima;
    }

    private static Vehiculo? MejorAjuste(Vehiculo[] flota, double pesoKg)
    {
        Vehiculo? mejor = null;
        foreach (Vehiculo vehiculo in flota)
        {
            if (vehiculo.Estado == EstadoVehiculo.EnBase && vehiculo.Cabe(pesoKg)
                && (mejor is null || vehiculo.CapacidadDisponibleKg < mejor.CapacidadDisponibleKg))
            {
                mejor = vehiculo;
            }
        }

        return mejor;
    }

    private bool IntentarEjecutar(IOperacionRevertible operacion)
    {
        try
        {
            _auditoria.Ejecutar(operacion);
            return true;
        }
        catch (DesbordamientoException)
        {
            return false; // historial lleno: la operacion no se ejecuto
        }
    }

    private static string Kg(double valor) => valor.ToString("0.##", CultureInfo.InvariantCulture);
}
