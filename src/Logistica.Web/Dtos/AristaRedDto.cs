namespace Logistica.Web.Dtos;

/// <summary>Calle del mapa: una por calle (las de doble sentido no se repiten).</summary>
/// <param name="Origen">Codigo de origen.</param>
/// <param name="Destino">Codigo de destino.</param>
/// <param name="Km">Distancia.</param>
/// <param name="DobleSentido">Si tambien existe destino -&gt; origen con la misma distancia.</param>
public sealed record AristaRedDto(string Origen, string Destino, double Km, bool DobleSentido);
