using System.Globalization;

namespace Logistica.Consola.EntradaSalida;

/// <summary>
/// Lectura VALIDADA de datos del usuario. Ante una entrada invalida muestra el motivo en rojo y repite la pregunta:
/// nunca lanza por culpa del usuario. La unica excepcion es <see cref="EntradaTerminadaException"/>, cuando la entrada
/// se acaba (<c>LeerLinea</c> devuelve <c>null</c>), para que la aplicacion salga limpia.
/// </summary>
public sealed class LectorEntrada
{
    private readonly IConsola _consola;

    /// <summary>Crea el lector.</summary>
    /// <param name="consola">Consola de la que se lee.</param>
    /// <exception cref="ArgumentNullException">Si la consola es <c>null</c>.</exception>
    public LectorEntrada(IConsola consola)
    {
        _consola = consola ?? throw new ArgumentNullException(nameof(consola));
    }

    /// <summary>Lee un entero en [min, max].</summary>
    /// <param name="prompt">Pregunta.</param>
    /// <param name="min">Minimo aceptado.</param>
    /// <param name="max">Maximo aceptado.</param>
    /// <returns>El entero leido.</returns>
    /// <exception cref="EntradaTerminadaException">Si la entrada se acabo.</exception>
    public int LeerEntero(string prompt, int min, int max)
    {
        while (true)
        {
            string linea = Leer($"{prompt} [{min}-{max}]: ");
            if (int.TryParse(linea, NumberStyles.Integer, CultureInfo.InvariantCulture, out int valor) && valor >= min && valor <= max)
            {
                return valor;
            }

            Invalido($"Escribe un numero entero entre {min} y {max}.");
        }
    }

    /// <summary>Lee un numero decimal finito en [min, max]. Acepta punto o coma decimal.</summary>
    /// <param name="prompt">Pregunta.</param>
    /// <param name="min">Minimo aceptado.</param>
    /// <param name="max">Maximo aceptado.</param>
    /// <returns>El numero leido.</returns>
    /// <exception cref="EntradaTerminadaException">Si la entrada se acabo.</exception>
    public double LeerDecimal(string prompt, double min, double max)
    {
        while (true)
        {
            string linea = Leer($"{prompt} [{Numero(min)}-{Numero(max)}]: ").Replace(',', '.');
            if (double.TryParse(linea, NumberStyles.Float, CultureInfo.InvariantCulture, out double valor)
                && double.IsFinite(valor) && valor >= min && valor <= max)
            {
                return valor;
            }

            Invalido($"Escribe un numero entre {Numero(min)} y {Numero(max)} (por ejemplo 12.5).");
        }
    }

    /// <summary>Lee un texto recortado de a lo mas <paramref name="maxLongitud"/> caracteres.</summary>
    /// <param name="prompt">Pregunta.</param>
    /// <param name="maxLongitud">Longitud maxima.</param>
    /// <param name="permitirVacio">Si es <c>true</c>, acepta una linea vacia.</param>
    /// <returns>El texto leido.</returns>
    /// <exception cref="EntradaTerminadaException">Si la entrada se acabo.</exception>
    public string LeerTexto(string prompt, int maxLongitud, bool permitirVacio = false)
    {
        while (true)
        {
            string linea = Leer($"{prompt}: ");
            if (linea.Length == 0 && !permitirVacio)
            {
                Invalido("El texto no puede estar vacio.");
            }
            else if (linea.Length > maxLongitud)
            {
                Invalido($"Escribe a lo mas {maxLongitud} caracteres.");
            }
            else
            {
                return linea;
            }
        }
    }

    /// <summary>Muestra las opciones numeradas desde 1 y una opcion 0, y lee la eleccion.</summary>
    /// <param name="opciones">Textos de las opciones.</param>
    /// <param name="textoCero">Texto de la opcion 0 (salir o volver).</param>
    /// <returns>0 o el numero de la opcion elegida (1..n).</returns>
    /// <exception cref="EntradaTerminadaException">Si la entrada se acabo.</exception>
    public int LeerOpcion(string[] opciones, string textoCero)
    {
        ArgumentNullException.ThrowIfNull(opciones);
        for (int i = 0; i < opciones.Length; i++)
        {
            _consola.EscribirLinea($"  {i + 1}) {opciones[i]}");
        }

        _consola.EscribirLinea($"  0) {textoCero}");
        return LeerEntero("Opcion", 0, opciones.Length);
    }

    /// <summary>Lee una respuesta si/no (s, si, n, no; sin distinguir mayusculas).</summary>
    /// <param name="prompt">Pregunta.</param>
    /// <returns><c>true</c> si respondio que si.</returns>
    /// <exception cref="EntradaTerminadaException">Si la entrada se acabo.</exception>
    public bool LeerSiNo(string prompt)
    {
        while (true)
        {
            string linea = Leer($"{prompt} (s/n): ").ToLowerInvariant();
            switch (linea)
            {
                case "s":
                case "si":
                case "sí":
                    return true;
                case "n":
                case "no":
                    return false;
                default:
                    Invalido("Responde s o n.");
                    break;
            }
        }
    }

    /// <summary>Muestra los valores de la enumeracion numerados desde 1 y lee uno.</summary>
    /// <typeparam name="T">Enumeracion.</typeparam>
    /// <param name="prompt">Pregunta.</param>
    /// <returns>El valor elegido.</returns>
    /// <exception cref="EntradaTerminadaException">Si la entrada se acabo.</exception>
    public T LeerEnum<T>(string prompt)
        where T : struct, Enum
    {
        T[] valores = Enum.GetValues<T>();
        _consola.EscribirLinea(prompt);
        for (int i = 0; i < valores.Length; i++)
        {
            _consola.EscribirLinea($"  {i + 1}) {valores[i]}");
        }

        return valores[LeerEntero("Opcion", 1, valores.Length) - 1];
    }

    private string Leer(string prompt)
    {
        _consola.Escribir(prompt);
        string? linea = _consola.LeerLinea();
        if (linea is null)
        {
            _consola.EscribirLinea();
            throw new EntradaTerminadaException();
        }

        return linea.Trim();
    }

    private void Invalido(string motivo) => _consola.EscribirColor($"Entrada invalida. {motivo}", ColorMensaje.Error);

    private static string Numero(double valor) => valor.ToString("0.##", CultureInfo.InvariantCulture);
}
