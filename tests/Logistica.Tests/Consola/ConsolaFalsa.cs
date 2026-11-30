using System.Text;
using Logistica.Consola.EntradaSalida;

namespace Logistica.Tests.Consola;

/// <summary>Consola de prueba: entradas programadas, salida capturada (con eco de lo "tecleado") y errores separados.</summary>
public sealed class ConsolaFalsa : IConsola
{
    private readonly Queue<string> _entradas;
    private readonly StringBuilder _salida = new();

    public ConsolaFalsa(params string[] entradas)
    {
        _entradas = new Queue<string>(entradas);
    }

    public string Salida => _salida.ToString();

    public List<string> Errores { get; } = new();

    public int Pausas { get; private set; }

    public int EntradasRestantes => _entradas.Count;

    public void Escribir(string texto) => _salida.Append(texto);

    public void EscribirLinea(string texto = "") => _salida.Append(texto).Append('\n');

    public void EscribirColor(string texto, ColorMensaje color)
    {
        if (color == ColorMensaje.Error)
        {
            Errores.Add(texto);
        }

        _salida.Append(texto).Append('\n');
    }

    public string? LeerLinea()
    {
        if (_entradas.Count == 0)
        {
            return null;
        }

        string linea = _entradas.Dequeue();
        _salida.Append(linea).Append('\n'); // eco, como en una terminal real
        return linea;
    }

    public void Pausar()
    {
        Pausas++;
        _salida.Append("[pausa]\n");
    }

    public void Limpiar()
    {
    }
}
