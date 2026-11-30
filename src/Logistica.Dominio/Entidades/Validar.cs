using System.Globalization;

namespace Logistica.Dominio.Entidades;

/// <summary>
/// Validaciones de datos de entrada compartidas por las entidades. Lanzan las excepciones de argumento de .NET
/// (regla de AGENTS.md: los ARGUMENTOS invalidos usan <see cref="ArgumentException"/> y derivadas).
/// </summary>
internal static class Validar
{
    /// <summary>Texto no nulo ni en blanco y de a lo mas <paramref name="maximo"/> caracteres; devuelve el texto recortado.</summary>
    public static string Texto(string? valor, string nombre, int maximo = int.MaxValue)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            throw new ArgumentException($"{nombre} es obligatorio.", nombre);
        }

        string recortado = valor.Trim();
        if (recortado.Length > maximo)
        {
            throw new ArgumentException($"{nombre} admite a lo mas {maximo} caracteres (tiene {recortado.Length}).", nombre);
        }

        return recortado;
    }

    /// <summary>Codigo postal mexicano: exactamente 5 digitos ASCII.</summary>
    public static string CodigoPostal(string? valor, string nombre)
    {
        if (valor is null || valor.Length != 5 || !SoloDigitos(valor, 0, valor.Length))
        {
            throw new ArgumentException($"{nombre} debe tener exactamente 5 digitos (recibido: '{valor}').", nombre);
        }

        return valor;
    }

    /// <summary>Numero de guia: "GUIA-" seguido de 6 a 10 digitos ASCII.</summary>
    public static string NumeroGuia(string? valor, string nombre)
    {
        const string Prefijo = "GUIA-";
        bool valido = valor is not null
            && valor.StartsWith(Prefijo, StringComparison.Ordinal)
            && valor.Length - Prefijo.Length >= 6
            && valor.Length - Prefijo.Length <= 10
            && SoloDigitos(valor, Prefijo.Length, valor.Length);
        if (!valido)
        {
            throw new ArgumentException($"{nombre} debe tener el formato GUIA- seguido de 6 a 10 digitos (recibido: '{valor}').", nombre);
        }

        return valor!;
    }

    /// <summary>Numero finito mayor que 0 y, si se indica, menor o igual a <paramref name="maximo"/>.</summary>
    public static double Positivo(double valor, string nombre, double maximo = double.MaxValue)
    {
        if (!double.IsFinite(valor) || valor <= 0 || valor > maximo)
        {
            string limite = maximo == double.MaxValue ? string.Empty : $" y menor o igual a {maximo.ToString(CultureInfo.InvariantCulture)}";
            throw new ArgumentOutOfRangeException(nombre, valor, $"{nombre} debe ser un numero finito mayor que 0{limite}.");
        }

        return valor;
    }

    /// <summary>Valor de enumeracion definido.</summary>
    public static TEnum Enumeracion<TEnum>(TEnum valor, string nombre)
        where TEnum : struct, Enum
    {
        if (!Enum.IsDefined(valor))
        {
            throw new ArgumentOutOfRangeException(nombre, valor, $"{nombre} no es un valor valido de {typeof(TEnum).Name}.");
        }

        return valor;
    }

    // char.IsDigit acepta digitos de otros alfabetos (p. ej. arabigo-indicos); aqui solo '0'..'9'.
    private static bool SoloDigitos(string texto, int desde, int hasta)
    {
        for (int i = desde; i < hasta; i++)
        {
            if (texto[i] < '0' || texto[i] > '9')
            {
                return false;
            }
        }

        return true;
    }
}
