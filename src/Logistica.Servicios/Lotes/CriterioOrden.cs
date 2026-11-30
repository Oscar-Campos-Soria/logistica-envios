namespace Logistica.Servicios.Lotes;

/// <summary>Criterio de orden de un lote de paquetes.</summary>
public enum CriterioOrden
{
    /// <summary>Por peso.</summary>
    Peso = 0,

    /// <summary>Por codigo postal de destino.</summary>
    CodigoPostal = 1,

    /// <summary>Por urgencia (Express primero).</summary>
    Urgencia = 2,

    /// <summary>Por urgencia y luego por peso.</summary>
    UrgenciaLuegoPeso = 3,

    /// <summary>Por numero de guia.</summary>
    NumeroGuia = 4,
}
