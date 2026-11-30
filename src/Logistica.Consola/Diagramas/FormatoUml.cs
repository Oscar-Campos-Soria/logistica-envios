using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;

namespace Logistica.Consola.Diagramas;

/// <summary>Nombres de tipos en notacion de C# y escape de etiquetas de registros de Graphviz para los diagramas UML.</summary>
public static class FormatoUml
{
    private static readonly (string Nombre, string Alias)[] Alias =
    {
        ("System.Void", "void"), ("System.Int32", "int"), ("System.Int64", "long"), ("System.Double", "double"), ("System.Boolean", "bool"),
        ("System.String", "string"), ("System.Object", "object"), ("System.Char", "char"), ("System.Byte", "byte"), ("System.UInt32", "uint"),
        ("System.UInt64", "ulong"), ("System.Decimal", "decimal"), ("System.Single", "float"),
    };

    /// <summary>Nombre del tipo como se escribe en C#: alias (<c>int</c>), genericos (<c>Pila&lt;T&gt;</c>), arreglos, anulables y tuplas.</summary>
    /// <remarks>Tiempo O(k) con k = tipos anidados en la firma, espacio O(k).</remarks>
    /// <param name="tipo">Tipo.</param>
    /// <returns>El nombre.</returns>
    public static string Nombre(Type tipo)
    {
        ArgumentNullException.ThrowIfNull(tipo);
        if (tipo.IsByRef || tipo.IsPointer)
        {
            return Nombre(tipo.GetElementType()!);
        }

        if (tipo.IsArray)
        {
            return Nombre(tipo.GetElementType()!) + "[" + new string(',', tipo.GetArrayRank() - 1) + "]";
        }

        if (tipo.IsGenericParameter)
        {
            return tipo.Name;
        }

        foreach ((string nombre, string alias) in Alias)
        {
            if (tipo.FullName == nombre)
            {
                return alias;
            }
        }

        return tipo.IsGenericType ? NombreGenerico(tipo) : tipo.Name;
    }

    /// <summary>Nombre sin argumentos genericos (identificador del nodo en el diagrama).</summary>
    /// <param name="tipo">Tipo.</param>
    /// <returns>El nombre corto.</returns>
    public static string NombreCorto(Type tipo)
    {
        ArgumentNullException.ThrowIfNull(tipo);
        int comilla = tipo.Name.IndexOf('`', StringComparison.Ordinal);
        return comilla < 0 ? tipo.Name : tipo.Name[..comilla];
    }

    /// <summary>Escapa los caracteres con significado en las etiquetas de registro de Graphviz.</summary>
    /// <param name="texto">Texto.</param>
    /// <returns>Texto escapado.</returns>
    public static string Escapar(string texto)
    {
        ArgumentNullException.ThrowIfNull(texto);
        var salida = new StringBuilder(texto.Length + 8);
        foreach (char c in texto)
        {
            if (c is '{' or '}' or '|' or '<' or '>' or '"' or '\\')
            {
                salida.Append('\\');
            }

            salida.Append(c);
        }

        return salida.ToString();
    }

    /// <summary>Indica si el miembro lo genero el compilador (metodos anonimos, maquinas de estado, miembros de records).</summary>
    /// <param name="miembro">Miembro.</param>
    /// <returns><c>true</c> si es generado.</returns>
    public static bool EsGenerado(MemberInfo miembro)
    {
        ArgumentNullException.ThrowIfNull(miembro);
        return miembro.Name.Contains('<', StringComparison.Ordinal) || miembro.IsDefined(typeof(CompilerGeneratedAttribute), false);
    }

    private static string NombreGenerico(Type tipo)
    {
        Type[] argumentos = tipo.GetGenericArguments();
        if (tipo.IsGenericType && tipo.GetGenericTypeDefinition() == typeof(Nullable<>))
        {
            return Nombre(argumentos[0]) + "?";
        }

        var nombres = new string[argumentos.Length];
        for (int i = 0; i < argumentos.Length; i++)
        {
            nombres[i] = Nombre(argumentos[i]);
        }

        string lista = string.Join(", ", nombres);
        return tipo.FullName?.StartsWith("System.ValueTuple", StringComparison.Ordinal) == true ? $"({lista})" : $"{NombreCorto(tipo)}<{lista}>";
    }
}
