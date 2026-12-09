using System.Reflection;
using System.Text;
using Logistica.Estructuras;
using Logistica.Estructuras.Lineales;

namespace Logistica.Consola.Diagramas;

/// <summary>
/// Diagrama de clases UML (DOT de Graphviz con nodos de registro) generado POR REFLEXION desde los tipos reales: nombre
/// con estereotipo, atributos clave (propiedades publicas y campos), metodos publicos clave (con un limite para que se
/// lea) y relaciones inferidas: herencia y realizacion (triangulo hueco), composicion o agregacion a partir de los campos
/// (rombo) y dependencia «usa» a partir de las firmas de los metodos. Nada se escribe a mano.
/// </summary>
public static class DiagramaClases
{
    /// <summary>Maximo de atributos por clase; el resto se resume en una linea.</summary>
    public const int MaximoAtributos = 4;

    /// <summary>Longitud maxima de una linea de miembro; las mas largas se recortan con "…" para que el diagrama quepa
    /// al ancho de la pagina con letra legible.</summary>
    public const int LongitudMaximaLinea = 34;

    /// <summary>Maximo de metodos por clase; el resto se resume en una linea.</summary>
    public const int MaximoMetodos = 4;

    private const BindingFlags Declarados = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    private static readonly string[] MetodosOmitidos = { "ToString", "Equals", "GetHashCode", "Deconstruct", "PrintMembers", "Finalize" };

    /// <summary>Busca tipos por nombre corto (sin aridad generica) en un ensamblado, incluidos los internos.</summary>
    /// <remarks>Tiempo O(n · t) con n = nombres y t = tipos del ensamblado.</remarks>
    /// <param name="ensamblado">Ensamblado.</param>
    /// <param name="nombres">Nombres cortos.</param>
    /// <returns>Los tipos en el mismo orden.</returns>
    /// <exception cref="InvalidOperationException">Si algun nombre no existe (el diagrama quedaria desactualizado).</exception>
    public static Type[] Tipos(Assembly ensamblado, params string[] nombres)
    {
        ArgumentNullException.ThrowIfNull(ensamblado);
        ArgumentNullException.ThrowIfNull(nombres);
        Type[] todos = ensamblado.GetTypes();
        var tipos = new Type[nombres.Length];
        for (int i = 0; i < nombres.Length; i++)
        {
            tipos[i] = Array.Find(todos, t => !t.IsNested && FormatoUml.NombreCorto(t) == nombres[i])
                ?? throw new InvalidOperationException($"El tipo '{nombres[i]}' no existe en {ensamblado.GetName().Name}.");
        }

        return tipos;
    }

    /// <summary>Genera el diagrama de los tipos indicados.</summary>
    /// <remarks>Tiempo O(T · m), con T = tipos y m = miembros por tipo; espacio O(T · m) del texto.</remarks>
    /// <param name="titulo">Titulo del diagrama.</param>
    /// <param name="tipos">Tipos a dibujar (las relaciones solo se trazan entre ellos).</param>
    /// <param name="horizontal">Si es <c>true</c>, las flechas van de izquierda a derecha (para diagramas anchos y planos).</param>
    /// <returns>El texto DOT.</returns>
    public static string Generar(string titulo, Type[] tipos, bool horizontal = false)
    {
        ArgumentNullException.ThrowIfNull(titulo);
        ArgumentNullException.ThrowIfNull(tipos);
        var dot = new StringBuilder();
        dot.Append("digraph ").Append(ExportacionDot.Texto(titulo)).AppendLine(" {");
        dot.Append("  rankdir=").Append(horizontal ? "RL" : "BT").AppendLine(";");
        dot.AppendLine("  graph [fontname=\"Liberation Sans\", nodesep=0.15, ranksep=0.4, pad=0.05];"); // sin titulo: lo da el documento
        dot.AppendLine("  node [shape=record, fontname=\"Liberation Sans\", fontsize=9];");
        dot.AppendLine("  edge [fontname=\"Liberation Sans\", fontsize=8];");
        foreach (Type tipo in tipos)
        {
            dot.Append("  ").Append(ExportacionDot.Texto(FormatoUml.NombreCorto(tipo))).Append(" [label=\"").Append(Registro(tipo, horizontal)).AppendLine("\"];");
        }

        RelacionesUml.Escribir(dot, tipos);
        return dot.AppendLine("}").ToString();
    }

    /// <summary>
    /// Registro UML (nombre | atributos | metodos) apilado en vertical. Con rankdir horizontal Graphviz gira los registros,
    /// asi que entonces se omiten las llaves externas para conservar la pila vertical.
    /// </summary>
    private static string Registro(Type tipo, bool horizontal)
    {
        var texto = new StringBuilder(horizontal ? string.Empty : "{");
        string estereotipo = Estereotipo(tipo);
        if (estereotipo.Length > 0)
        {
            texto.Append(FormatoUml.Escapar(estereotipo)).Append("\\n");
        }

        texto.Append(FormatoUml.Escapar(FormatoUml.Nombre(tipo)));
        if (tipo.IsEnum)
        {
            texto.Append('|').Append(Lineas(Enum.GetNames(tipo), MaximoMetodos + MaximoAtributos));
            return texto.Append(horizontal ? string.Empty : "}").ToString();
        }

        texto.Append('|').Append(Lineas(Atributos(tipo), MaximoAtributos));
        texto.Append('|').Append(Lineas(Metodos(tipo), MaximoMetodos));
        return texto.Append(horizontal ? string.Empty : "}").ToString();
    }

    private static string Estereotipo(Type tipo)
    {
        var partes = new ArregloDinamico<string>();
        if (tipo.IsInterface)
        {
            partes.Agregar("«interface»");
        }
        else if (tipo.IsEnum)
        {
            partes.Agregar("«enumeration»");
        }
        else if (tipo.IsAbstract && tipo.IsSealed)
        {
            partes.Agregar("«static»");
        }
        else if (tipo.IsAbstract)
        {
            partes.Agregar("«abstract»");
        }
        else if (tipo.GetMethod("<Clone>$") is not null || tipo.GetProperty("EqualityContract", Declarados) is not null || EsRecordStruct(tipo))
        {
            partes.Agregar(tipo.IsValueType ? "«record struct»" : "«record»");
        }
        else if (tipo.IsValueType)
        {
            partes.Agregar("«struct»");
        }

        if (!tipo.IsPublic)
        {
            partes.Agregar("«internal»");
        }

        return string.Join(" ", partes.ACopiaArreglo());
    }

    /// <summary>Un record struct no tiene EqualityContract: se reconoce por su PrintMembers generado.</summary>
    private static bool EsRecordStruct(Type tipo) =>
        tipo.IsValueType && tipo.GetMethod("PrintMembers", Declarados) is { } metodo && FormatoUml.EsGenerado(metodo);

    private static string[] Atributos(Type tipo)
    {
        var lineas = new ArregloDinamico<string>();
        foreach (PropertyInfo propiedad in tipo.GetProperties(Declarados))
        {
            MethodInfo? lectura = propiedad.GetMethod;
            if (lectura is { IsPublic: true } && propiedad.GetIndexParameters().Length == 0 && propiedad.Name != "EqualityContract")
            {
                lineas.Agregar($"+ {(lectura.IsStatic ? "static " : string.Empty)}{propiedad.Name} : {FormatoUml.Nombre(propiedad.PropertyType)}");
            }
        }

        foreach (FieldInfo campo in tipo.GetFields(Declarados))
        {
            if (!FormatoUml.EsGenerado(campo) && !tipo.IsEnum)
            {
                string signo = campo.IsPublic ? "+" : "-";
                string modo = campo.IsLiteral ? "const " : campo.IsStatic ? "static " : string.Empty;
                lineas.Agregar($"{signo} {modo}{campo.Name} : {FormatoUml.Nombre(campo.FieldType)}");
            }
        }

        return lineas.ACopiaArreglo();
    }

    private static string[] Metodos(Type tipo)
    {
        var lineas = new ArregloDinamico<string>();
        var vistos = new ArregloDinamico<string>();
        foreach (MethodInfo metodo in tipo.GetMethods(Declarados))
        {
            if (!metodo.IsPublic || metodo.IsSpecialName || FormatoUml.EsGenerado(metodo)
                || Array.IndexOf(MetodosOmitidos, metodo.Name) >= 0 || RelacionesUml.IndiceDe(vistos, metodo.Name) >= 0)
            {
                continue;
            }

            vistos.Agregar(metodo.Name);
            lineas.Agregar(Firma(metodo));
        }

        return lineas.ACopiaArreglo();
    }

    private static string Firma(MethodInfo metodo)
    {
        ParameterInfo[] parametros = metodo.GetParameters();
        var tipos = new string[parametros.Length];
        for (int i = 0; i < parametros.Length; i++)
        {
            tipos[i] = FormatoUml.Nombre(parametros[i].ParameterType);
        }

        Type[] genericos = metodo.IsGenericMethod ? metodo.GetGenericArguments() : Type.EmptyTypes;
        string argumentos = genericos.Length == 0 ? string.Empty : "<" + string.Join(", ", Array.ConvertAll(genericos, FormatoUml.Nombre)) + ">";
        return $"+ {(metodo.IsStatic ? "static " : string.Empty)}{metodo.Name}{argumentos}({string.Join(", ", tipos)}) : {FormatoUml.Nombre(metodo.ReturnType)}";
    }

    private static string Lineas(string[] lineas, int maximo)
    {
        var texto = new StringBuilder();
        int mostradas = Math.Min(lineas.Length, maximo);
        for (int i = 0; i < mostradas; i++)
        {
            string linea = lineas[i].Length > LongitudMaximaLinea ? lineas[i][..(LongitudMaximaLinea - 1)] + "…" : lineas[i];
            texto.Append(FormatoUml.Escapar(linea)).Append("\\l");
        }

        if (lineas.Length > maximo)
        {
            texto.Append(FormatoUml.Escapar($"… (+{lineas.Length - maximo} más)")).Append("\\l");
        }

        return texto.ToString();
    }
}
