using System.Globalization;
using System.Text;

namespace Logistica.Servicios.Ruteo;

/// <summary>Formato de texto compartido por rutas y recorridos.</summary>
internal static class FormatoRuta
{
    public static string Km(double valor) => valor.ToString("0.0", CultureInfo.InvariantCulture);

    public static string HojaDeRuta(string titulo, TramoEntrega[] tramos, double totalKm)
    {
        var texto = new StringBuilder();
        texto.Append(titulo).Append(": ").Append(Km(totalKm)).AppendLine(" km");
        if (tramos.Length == 0)
        {
            texto.Append("  (sin tramos: el origen es el destino)");
            return texto.ToString();
        }

        for (int i = 0; i < tramos.Length; i++)
        {
            TramoEntrega t = tramos[i];
            texto.Append("  ").Append((i + 1).ToString(CultureInfo.InvariantCulture).PadLeft(2)).Append(". ")
                .Append(t.Desde.Codigo).Append(" (").Append(t.Desde.Nombre).Append(") -> ")
                .Append(t.Hacia.Codigo).Append(" (").Append(t.Hacia.Nombre).Append("): ")
                .Append(Km(t.DistanciaKm)).Append(" km, acumulado ").Append(Km(t.AcumuladoKm)).Append(" km");
            if (i < tramos.Length - 1)
            {
                texto.AppendLine();
            }
        }

        return texto.ToString();
    }
}
