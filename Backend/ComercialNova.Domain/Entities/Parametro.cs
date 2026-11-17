namespace ComercialNova.Domain.Entities;

/// <summary>Tabla <c>nova.parametro</c> (clave natural <c>clave</c>).</summary>
public sealed class Parametro
{
    public const string ReservaMinutos = "RESERVA_MINUTOS";

    /// <summary>Clave opcional. No existe en el script original; si un DBA la crea, se usa para calcular el impuesto.</summary>
    public const string IvaPorcentaje = "IVA_PORCENTAJE";

    public string Clave { get; set; } = string.Empty;
    public string Valor { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
}
