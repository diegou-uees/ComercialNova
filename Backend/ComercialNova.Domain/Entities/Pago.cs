namespace ComercialNova.Domain.Entities;

/// <summary>Tabla <c>nova.pago</c> (un pago por pedido). Pago simulado.</summary>
public sealed class Pago
{
    public long PagoId { get; set; }
    public long PedidoId { get; set; }
    public DateTime Fecha { get; set; }
    public decimal Monto { get; set; }
    public string Metodo { get; set; } = string.Empty;
    public string? Referencia { get; set; }
    public string Estado { get; set; } = string.Empty;
}
