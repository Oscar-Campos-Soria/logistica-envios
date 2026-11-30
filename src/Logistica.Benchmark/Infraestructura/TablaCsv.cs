using System.Globalization;
using System.Text;
using Logistica.Estructuras.Lineales;

namespace Logistica.Benchmark.Infraestructura;

/// <summary>Acumula filas y las escribe como CSV (separador coma, punto decimal, <see cref="CultureInfo.InvariantCulture"/>).</summary>
public sealed class TablaCsv
{
    /// <summary>Columnas comunes a todos los escenarios, en este orden.</summary>
    public static readonly string[] ColumnasComunes =
    {
        "escenario", "algoritmo", "patron", "n", "repeticiones", "mediana_ms", "min_ms", "max_ms", "desv_ms",
        "cpu_mediana_ms", "comparaciones", "teorico", "razon_empirica_teorica",
    };

    private readonly string[] _columnas;
    private readonly ArregloDinamico<string> _filas = new();

    /// <summary>Crea la tabla con las columnas comunes mas las propias del escenario.</summary>
    /// <param name="columnasExtra">Columnas propias.</param>
    public TablaCsv(params string[] columnasExtra)
    {
        _columnas = new string[ColumnasComunes.Length + columnasExtra.Length];
        ColumnasComunes.CopyTo(_columnas, 0);
        columnasExtra.CopyTo(_columnas, ColumnasComunes.Length);
    }

    /// <summary>Encabezado CSV.</summary>
    public string Encabezado => string.Join(",", _columnas);

    /// <summary>Filas agregadas.</summary>
    public int Filas => _filas.Contar;

    /// <summary>Agrega una fila; debe tener exactamente un valor por columna. <c>null</c> se escribe como celda vacia.</summary>
    /// <param name="valores">Valores en el orden de las columnas.</param>
    /// <exception cref="ArgumentException">Si el numero de valores no coincide con el de columnas.</exception>
    public void Agregar(params object?[] valores)
    {
        if (valores.Length != _columnas.Length)
        {
            throw new ArgumentException($"Se esperaban {_columnas.Length} valores y llegaron {valores.Length}.", nameof(valores));
        }

        var fila = new StringBuilder();
        for (int i = 0; i < valores.Length; i++)
        {
            if (i > 0)
            {
                fila.Append(',');
            }

            fila.Append(Formatear(valores[i]));
        }

        _filas.Agregar(fila.ToString());
    }

    /// <summary>Escribe el archivo (sobrescribe).</summary>
    /// <param name="ruta">Ruta del CSV.</param>
    public void Guardar(string ruta)
    {
        var texto = new StringBuilder();
        texto.Append(Encabezado).Append('\n');
        foreach (string fila in _filas)
        {
            texto.Append(fila).Append('\n');
        }

        File.WriteAllText(ruta, texto.ToString());
    }

    private static string Formatear(object? valor) => valor switch
    {
        null => string.Empty,
        double d when double.IsNaN(d) => string.Empty,
        double d => d.ToString("0.######", CultureInfo.InvariantCulture),
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        string s when s.Contains(',', StringComparison.Ordinal) || s.Contains('"', StringComparison.Ordinal) => $"\"{s.Replace("\"", "\"\"", StringComparison.Ordinal)}\"",
        _ => valor.ToString() ?? string.Empty,
    };
}
