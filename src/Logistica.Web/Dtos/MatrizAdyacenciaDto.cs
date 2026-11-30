namespace Logistica.Web.Dtos;

/// <summary>Matriz de adyacencia: Km[i][j] = distancia de la arista directa i -&gt; j, 0 en la diagonal, null sin arista.</summary>
/// <param name="Codigos">Codigos de filas y columnas.</param>
/// <param name="Km">Filas de la matriz.</param>
public sealed record MatrizAdyacenciaDto(string[] Codigos, double?[][] Km);
