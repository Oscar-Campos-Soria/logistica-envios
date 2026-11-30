using System.Reflection;
using System.Text;
using Logistica.Estructuras;
using Logistica.Estructuras.Lineales;

namespace Logistica.Consola.Diagramas;

/// <summary>
/// Relaciones UML inferidas por reflexion entre los tipos de un diagrama:
/// <list type="bullet">
/// <item>herencia: la clase base esta en el diagrama (linea continua, triangulo hueco);</item>
/// <item>realizacion: interfaz implementada directamente (linea punteada, triangulo hueco);</item>
/// <item>composicion (rombo relleno): campo de un tipo de valor, de un nodo enlazado (tipo autorreferente) o una coleccion
/// (arreglo o generico) de elementos del diagrama; agregacion (rombo hueco): referencia a otra clase;</item>
/// <item>dependencia «usa»: el tipo aparece en la firma de un metodo (incluidas las lambdas que genera el compilador).</item>
/// </list>
/// </summary>
internal static class RelacionesUml
{
    private const BindingFlags Todos = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    public static void Escribir(StringBuilder dot, Type[] tipos)
    {
        foreach (Type tipo in tipos)
        {
            var relacionados = new ArregloDinamico<Type>();
            Herencia(dot, tipos, tipo, relacionados);
            Realizaciones(dot, tipos, tipo, relacionados);
            Asociaciones(dot, tipos, tipo, relacionados);
            Dependencias(dot, tipos, tipo, relacionados);
        }
    }

    /// <summary>Posicion de <paramref name="buscado"/> en el arreglo, o -1 (busqueda secuencial).</summary>
    public static int IndiceDe<T>(ArregloDinamico<T> arreglo, T buscado)
    {
        for (int i = 0; i < arreglo.Contar; i++)
        {
            if (EqualityComparer<T>.Default.Equals(arreglo[i], buscado))
            {
                return i;
            }
        }

        return -1;
    }

    private static Type Normalizar(Type tipo) => tipo.IsGenericType && !tipo.IsGenericTypeDefinition ? tipo.GetGenericTypeDefinition() : tipo;

    private static bool Contiene(Type[] tipos, Type tipo)
    {
        Type buscado = Normalizar(tipo);
        return Array.Exists(tipos, t => Normalizar(t) == buscado);
    }

    private static void Arista(StringBuilder dot, Type desde, Type hacia, string atributos) =>
        dot.Append("  ").Append(ExportacionDot.Texto(FormatoUml.NombreCorto(desde))).Append(" -> ")
            .Append(ExportacionDot.Texto(FormatoUml.NombreCorto(hacia))).Append(" [").Append(atributos).AppendLine("];");

    private static void Herencia(StringBuilder dot, Type[] tipos, Type tipo, ArregloDinamico<Type> relacionados)
    {
        if (tipo.BaseType is { } baseTipo && Contiene(tipos, baseTipo))
        {
            Arista(dot, tipo, baseTipo, "arrowhead=empty");
            relacionados.Agregar(Normalizar(baseTipo));
        }
    }

    private static void Realizaciones(StringBuilder dot, Type[] tipos, Type tipo, ArregloDinamico<Type> relacionados)
    {
        Type[] interfaces = tipo.GetInterfaces();
        foreach (Type interfaz in interfaces)
        {
            Type normal = Normalizar(interfaz);
            bool heredada = tipo.BaseType is { } b && Array.Exists(b.GetInterfaces(), i => Normalizar(i) == normal);
            bool indirecta = Array.Exists(interfaces, otra => Normalizar(otra) != normal && Array.Exists(otra.GetInterfaces(), i => Normalizar(i) == normal));
            if (Contiene(tipos, interfaz) && !heredada && !indirecta && IndiceDe(relacionados, normal) < 0)
            {
                Arista(dot, tipo, interfaz, "style=dashed, arrowhead=empty");
                relacionados.Agregar(normal);
            }
        }
    }

    private static void Asociaciones(StringBuilder dot, Type[] tipos, Type tipo, ArregloDinamico<Type> relacionados)
    {
        var destinos = new ArregloDinamico<Type>();
        var etiquetas = new ArregloDinamico<string>();
        var colecciones = new ArregloDinamico<bool>();
        foreach (FieldInfo campo in tipo.GetFields(Todos))
        {
            if (campo.IsStatic || (FormatoUml.EsGenerado(campo) && !campo.Name.EndsWith(">k__BackingField", StringComparison.Ordinal)))
            {
                continue;
            }

            string nombre = campo.Name.StartsWith('<') ? campo.Name[1..campo.Name.IndexOf('>', StringComparison.Ordinal)] : campo.Name;
            var referidos = new ArregloDinamico<(Type Tipo, bool Directo)>();
            Referencias(campo.FieldType, true, tipos, referidos);
            foreach ((Type referido, bool directo) in referidos)
            {
                int i = IndiceDe(destinos, referido);
                if (i < 0)
                {
                    destinos.Agregar(referido);
                    etiquetas.Agregar(nombre);
                    colecciones.Agregar(!directo);
                }
                else if (Array.IndexOf(etiquetas[i].Split(", "), nombre) < 0)
                {
                    etiquetas[i] = etiquetas[i] + ", " + nombre;
                }
            }
        }

        for (int i = 0; i < destinos.Contar; i++)
        {
            Arista(dot, tipo, destinos[i], Asociacion(tipo, destinos[i], etiquetas[i], colecciones[i]));
            relacionados.Agregar(destinos[i]);
        }
    }

    private static string Asociacion(Type tipo, Type destino, string etiqueta, bool coleccion)
    {
        string texto = ExportacionDot.Texto(etiqueta);
        if (Normalizar(tipo) == destino)
        {
            return $"arrowhead=vee, label={texto}"; // auto-asociacion (enlace de un nodo con otro)
        }

        bool compuesto = destino.IsValueType || coleccion || EsAutorreferente(destino);
        string multiplicidad = coleccion ? ", headlabel=\"*\"" : string.Empty;
        return $"dir=both, arrowtail={(compuesto ? "diamond" : "odiamond")}, arrowhead=vee, label={texto}{multiplicidad}";
    }

    /// <summary>Un nodo enlazado tiene un campo de su propio tipo: el contenedor que lo usa lo compone.</summary>
    private static bool EsAutorreferente(Type tipo)
    {
        foreach (FieldInfo campo in tipo.GetFields(Todos))
        {
            if (!campo.IsStatic && Normalizar(campo.FieldType) == tipo)
            {
                return true;
            }
        }

        return false;
    }

    private static void Dependencias(StringBuilder dot, Type[] tipos, Type tipo, ArregloDinamico<Type> relacionados)
    {
        var usados = new ArregloDinamico<(Type Tipo, bool Directo)>();
        FirmasDe(tipo, tipos, usados);
        foreach (Type anidado in tipo.GetNestedTypes(BindingFlags.NonPublic))
        {
            if (FormatoUml.EsGenerado(anidado))
            {
                FirmasDe(anidado, tipos, usados); // lambdas y clausuras
            }
        }

        foreach ((Type usado, bool _) in usados)
        {
            if (usado != Normalizar(tipo) && IndiceDe(relacionados, usado) < 0)
            {
                Arista(dot, tipo, usado, "style=dashed, arrowhead=vee, label=\"«usa»\"");
                relacionados.Agregar(usado);
            }
        }
    }

    private static void FirmasDe(Type tipo, Type[] tipos, ArregloDinamico<(Type Tipo, bool Directo)> usados)
    {
        foreach (MethodBase metodo in Metodos(tipo))
        {
            foreach (ParameterInfo parametro in metodo.GetParameters())
            {
                Referencias(parametro.ParameterType, true, tipos, usados);
            }

            if (metodo is MethodInfo conRetorno)
            {
                Referencias(conRetorno.ReturnType, true, tipos, usados);
            }
        }
    }

    private static MethodBase[] Metodos(Type tipo)
    {
        MethodInfo[] metodos = tipo.GetMethods(Todos);
        ConstructorInfo[] constructores = tipo.GetConstructors(Todos);
        var todos = new MethodBase[metodos.Length + constructores.Length];
        metodos.CopyTo(todos, 0);
        constructores.CopyTo(todos, metodos.Length);
        return todos;
    }

    /// <summary>Tipos del diagrama mencionados en <paramref name="tipo"/>: el mismo, el elemento de un arreglo o un argumento generico.</summary>
    private static void Referencias(Type tipo, bool directo, Type[] tipos, ArregloDinamico<(Type Tipo, bool Directo)> salida)
    {
        if (tipo.IsByRef || tipo.IsArray || tipo.IsPointer)
        {
            Referencias(tipo.GetElementType()!, directo && tipo.IsByRef, tipos, salida);
            return;
        }

        if (!tipo.IsGenericParameter && Contiene(tipos, tipo))
        {
            Type normal = Normalizar(tipo);
            bool repetido = false;
            foreach ((Type previo, bool _) in salida)
            {
                repetido |= previo == normal;
            }

            if (!repetido)
            {
                salida.Agregar((normal, directo));
            }
        }

        if (tipo.IsGenericType)
        {
            bool anulable = tipo.GetGenericTypeDefinition() == typeof(Nullable<>);
            foreach (Type argumento in tipo.GetGenericArguments())
            {
                Referencias(argumento, directo && anulable, tipos, salida);
            }
        }
    }
}
