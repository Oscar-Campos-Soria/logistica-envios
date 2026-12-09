using System.Globalization;
using Logistica.Estructuras.Excepciones;
using Logistica.Estructuras.Lineales;
using Logistica.Servicios.Comun;

namespace Logistica.Servicios.Auditoria;

/// <summary>
/// Historial de operaciones con DESHACER y REHACER (patron Command) mas una BITACORA inmutable.
/// </summary>
/// <remarks>
/// <para><b>Dos pilas.</b> <c>_deshacer</c> guarda las operaciones ejecutadas (la cima es la mas reciente).
/// <see cref="Deshacer"/> revierte la cima y la mueve a <c>_rehacer</c>; <see cref="Rehacer"/> la vuelve a ejecutar y la
/// regresa a <c>_deshacer</c>. Ejecutar una operacion NUEVA vacia <c>_rehacer</c>: la historia alternativa deja de ser
/// valida (igual que en un editor de texto).</para>
/// <para><b>Capacidad.</b> Ambas pilas tienen capacidad maxima <see cref="CapacidadHistorial"/>; como una operacion
/// solo puede estar en una de las dos y <c>_rehacer</c> se vacia al ejecutar, la suma nunca la supera. Si
/// <c>_deshacer</c> esta llena, <see cref="Ejecutar"/> lanza <see cref="DesbordamientoException"/> ANTES de ejecutar:
/// la operacion NO ocurre. Se prefirio rechazar a descartar en silencio la operacion mas antigua, porque una pila solo
/// permite quitar la cima (descartar el fondo exigiria otra estructura) y porque perder historial sin avisar seria peor
/// para la auditoria.</para>
/// <para><b>Consistencia.</b> Si una operacion lanza al ejecutar, revertir o rehacer, las pilas quedan EXACTAMENTE como
/// estaban: primero se ejecuta la accion y solo si termina bien se mueve el registro. La bitacora solo registra lo que
/// termino bien.</para>
/// <para><b>Bitacora.</b> <see cref="ArregloDinamico{T}"/> que solo crece (nunca se borra ni se modifica): es la traza
/// transaccional de todo lo que se ejecuto, deshizo y rehizo, con su fecha.</para>
/// <para>Ejecutar, Deshacer y Rehacer: O(1) + el costo de la operacion; espacio O(h + b) con h = capacidad del
/// historial ocupada y b = entradas de la bitacora.</para>
/// </remarks>
public sealed class ServicioAuditoria
{
    /// <summary>Capacidad de historial por defecto.</summary>
    public const int CapacidadPorDefecto = 500;

    private readonly IReloj _reloj;
    private readonly Pila<RegistroOperacion> _deshacer;
    private readonly Pila<RegistroOperacion> _rehacer;
    private readonly ArregloDinamico<RegistroAuditoria> _bitacora = new();

    /// <summary>Crea el servicio de auditoria.</summary>
    /// <param name="reloj">Reloj para fechar los registros.</param>
    /// <param name="capacidadHistorial">Maximo de operaciones que se pueden deshacer; mayor que 0.</param>
    /// <exception cref="ArgumentNullException">Si el reloj es <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Si la capacidad no es positiva.</exception>
    public ServicioAuditoria(IReloj reloj, int capacidadHistorial = CapacidadPorDefecto)
    {
        _reloj = reloj ?? throw new ArgumentNullException(nameof(reloj));
        _deshacer = new Pila<RegistroOperacion>(capacidadHistorial);
        _rehacer = new Pila<RegistroOperacion>(capacidadHistorial);
    }

    /// <summary>Maximo de operaciones en el historial.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public int CapacidadHistorial => _deshacer.CapacidadMaxima!.Value;

    /// <summary>Indica si hay alguna operacion que deshacer.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public bool PuedeDeshacer => !_deshacer.EstaVacia;

    /// <summary>Indica si hay alguna operacion deshecha que rehacer.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public bool PuedeRehacer => !_rehacer.EstaVacia;

    /// <summary>Operaciones que se pueden deshacer.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public int CantidadDeshacer => _deshacer.Contar;

    /// <summary>Operaciones que se pueden rehacer.</summary>
    /// <remarks>Tiempo O(1), espacio O(1).</remarks>
    public int CantidadRehacer => _rehacer.Contar;

    /// <summary>Ejecuta una operacion nueva, la apila para poder deshacerla y vacia la pila de rehacer.</summary>
    /// <remarks>Tiempo O(1) + la operacion (O(r) para vaciar rehacer, con r = su tamano); espacio O(1).</remarks>
    /// <param name="operacion">Operacion a ejecutar.</param>
    /// <exception cref="ArgumentNullException">Si la operacion es <c>null</c>.</exception>
    /// <exception cref="DesbordamientoException">Si el historial esta lleno (la operacion NO se ejecuta).</exception>
    public void Ejecutar(IOperacionRevertible operacion)
    {
        ArgumentNullException.ThrowIfNull(operacion);
        if (_deshacer.Contar >= CapacidadHistorial)
        {
            throw new DesbordamientoException(
                $"El historial de auditoria esta lleno ({CapacidadHistorial} operaciones); la operacion no se ejecuto.");
        }

        operacion.Ejecutar(); // si lanza, nada se apila ni se borra
        DateTime ahora = _reloj.Ahora;
        _deshacer.Apilar(new RegistroOperacion(operacion, ahora));
        _rehacer.Limpiar();
        Registrar(ahora, TipoRegistroAuditoria.Ejecutar, operacion.Descripcion);
    }

    /// <summary>Revierte la operacion mas reciente y la deja disponible para rehacer.</summary>
    /// <remarks>Tiempo O(1) + la reversion; espacio O(1).</remarks>
    /// <returns>La operacion deshecha.</returns>
    /// <exception cref="EstructuraVaciaException">Si no hay nada que deshacer.</exception>
    public IOperacionRevertible Deshacer()
    {
        if (_deshacer.EstaVacia)
        {
            throw new EstructuraVaciaException("No hay operaciones que deshacer.");
        }

        RegistroOperacion registro = _deshacer.VerCima();
        registro.Operacion.Revertir(); // si lanza, la operacion sigue en la cima de deshacer
        _deshacer.Desapilar();
        _rehacer.Apilar(registro);
        Registrar(_reloj.Ahora, TipoRegistroAuditoria.Deshacer, registro.Operacion.Descripcion);
        return registro.Operacion;
    }

    /// <summary>Vuelve a ejecutar la ultima operacion deshecha.</summary>
    /// <remarks>Tiempo O(1) + la operacion; espacio O(1).</remarks>
    /// <returns>La operacion rehecha.</returns>
    /// <exception cref="EstructuraVaciaException">Si no hay nada que rehacer.</exception>
    public IOperacionRevertible Rehacer()
    {
        if (_rehacer.EstaVacia)
        {
            throw new EstructuraVaciaException("No hay operaciones que rehacer.");
        }

        RegistroOperacion registro = _rehacer.VerCima();
        registro.Operacion.Ejecutar(); // si lanza, la operacion sigue en la cima de rehacer
        _rehacer.Desapilar();
        DateTime ahora = _reloj.Ahora;
        _deshacer.Apilar(registro with { FechaEjecucion = ahora });
        Registrar(ahora, TipoRegistroAuditoria.Rehacer, registro.Operacion.Descripcion);
        return registro.Operacion;
    }

    /// <summary>
    /// Confirma todas las operaciones del historial: vacia las pilas de deshacer y rehacer (ya no se pueden revertir) y
    /// suelta las referencias que guardaban (pedidos, vehiculos). La bitacora NO se borra: se le agrega un registro.
    /// Sirve como "cierre de turno" y para acotar la memoria del historial en sesiones largas.
    /// </summary>
    /// <remarks>Tiempo O(1) (las pilas sueltan su primer nodo), espacio O(1).</remarks>
    /// <returns>Cuantas operaciones se confirmaron (0 si el historial ya estaba vacio; entonces no se registra nada).</returns>
    public int VaciarHistorial()
    {
        int confirmadas = _deshacer.Contar + _rehacer.Contar;
        if (confirmadas == 0)
        {
            return 0;
        }

        _deshacer.Limpiar();
        _rehacer.Limpiar();
        Registrar(_reloj.Ahora, TipoRegistroAuditoria.VaciarHistorial, $"Historial vaciado: {confirmadas} operacion(es) confirmada(s)");
        return confirmadas;
    }

    /// <summary>Descripciones de las operaciones que se pueden deshacer, de la CIMA (la mas reciente) al fondo.</summary>
    /// <remarks>Tiempo O(h), espacio O(h).</remarks>
    /// <returns>Arreglo nuevo.</returns>
    public string[] OperacionesParaDeshacer() => Descripciones(_deshacer);

    /// <summary>Descripciones de las operaciones que se pueden rehacer, de la cima al fondo.</summary>
    /// <remarks>Tiempo O(r), espacio O(r).</remarks>
    /// <returns>Arreglo nuevo.</returns>
    public string[] OperacionesParaRehacer() => Descripciones(_rehacer);

    /// <summary>Copia de la bitacora completa, en orden cronologico.</summary>
    /// <remarks>Tiempo O(b), espacio O(b).</remarks>
    /// <returns>Arreglo nuevo con todos los registros.</returns>
    public RegistroAuditoria[] Bitacora() => _bitacora.ACopiaArreglo();

    /// <summary>
    /// Historial de un pedido: los registros de la bitacora cuya descripcion lo menciona ("pedido N" sin mas digitos
    /// despues, asi el 1 no se confunde con el 10), en orden cronologico.
    /// </summary>
    /// <remarks>Tiempo O(b · d), con d = longitud de la descripcion; espacio O(r) del resultado.</remarks>
    /// <param name="folio">Folio del pedido.</param>
    /// <returns>Arreglo nuevo (vacio si nunca se audito una operacion sobre el pedido).</returns>
    public RegistroAuditoria[] RegistrosDePedido(long folio)
    {
        string buscado = $"pedido {folio.ToString(CultureInfo.InvariantCulture)}";
        var registros = new ArregloDinamico<RegistroAuditoria>();
        foreach (RegistroAuditoria registro in _bitacora)
        {
            if (Menciona(registro.Descripcion, buscado))
            {
                registros.Agregar(registro);
            }
        }

        return registros.ACopiaArreglo();
    }

    private static bool Menciona(string texto, string buscado)
    {
        for (int i = texto.IndexOf(buscado, StringComparison.Ordinal); i >= 0; i = texto.IndexOf(buscado, i + 1, StringComparison.Ordinal))
        {
            int despues = i + buscado.Length;
            if (despues == texto.Length || !char.IsAsciiDigit(texto[despues]))
            {
                return true;
            }
        }

        return false;
    }

    private static string[] Descripciones(Pila<RegistroOperacion> pila)
    {
        var descripciones = new string[pila.Contar];
        int i = 0;
        foreach (RegistroOperacion registro in pila)
        {
            descripciones[i++] = registro.Operacion.Descripcion; // la pila se recorre de la cima al fondo
        }

        return descripciones;
    }

    private void Registrar(DateTime fecha, TipoRegistroAuditoria tipo, string descripcion) =>
        _bitacora.Agregar(new RegistroAuditoria(_bitacora.Contar + 1, fecha, tipo, descripcion));
}
