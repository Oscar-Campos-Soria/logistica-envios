using System.Globalization;
using Logistica.Dominio.Enumeraciones;

namespace Logistica.Dominio.Entidades;

/// <summary>Paquete fisico identificado por su numero de guia. Inmutable.</summary>
public sealed class Paquete
{
    /// <summary>Peso maximo admitido por paquete, en kg.</summary>
    public const double PesoMaximoKg = 1000;

    /// <summary>Crea un paquete validando sus datos.</summary>
    /// <param name="numeroGuia">"GUIA-" seguido de 6 a 10 digitos (p. ej. "GUIA-000123").</param>
    /// <param name="pesoKg">Mayor que 0 y menor o igual a 1000.</param>
    /// <param name="codigoPostal">Codigo postal de destino, exactamente 5 digitos.</param>
    /// <param name="prioridad">Prioridad de servicio.</param>
    /// <param name="clienteId">Id del cliente destinatario (mayor que 0).</param>
    /// <exception cref="ArgumentException">Si la guia o el codigo postal estan mal formados.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Si el peso, la prioridad o el id estan fuera de rango.</exception>
    public Paquete(string numeroGuia, double pesoKg, string codigoPostal, Prioridad prioridad, int clienteId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(clienteId);
        NumeroGuia = Validar.NumeroGuia(numeroGuia, nameof(numeroGuia));
        PesoKg = Validar.Positivo(pesoKg, nameof(pesoKg), PesoMaximoKg);
        CodigoPostal = Validar.CodigoPostal(codigoPostal, nameof(codigoPostal));
        Prioridad = Validar.Enumeracion(prioridad, nameof(prioridad));
        ClienteId = clienteId;
    }

    /// <summary>Numero de guia unico.</summary>
    public string NumeroGuia { get; }

    /// <summary>Peso en kg (0 &lt; peso &lt;= 1000).</summary>
    public double PesoKg { get; }

    /// <summary>Codigo postal de destino.</summary>
    public string CodigoPostal { get; }

    /// <summary>Prioridad de servicio.</summary>
    public Prioridad Prioridad { get; }

    /// <summary>Id del cliente destinatario.</summary>
    public int ClienteId { get; }

    /// <inheritdoc/>
    public override string ToString() =>
        $"{NumeroGuia} ({PesoKg.ToString("0.##", CultureInfo.InvariantCulture)} kg, {Prioridad}, CP {CodigoPostal})";
}
