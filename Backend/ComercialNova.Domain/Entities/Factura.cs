namespace ComercialNova.Domain.Entities;

/// <summary>Tabla <c>nova.factura</c>. Documento interno; no es comprobante electronico SRI.</summary>
public sealed class Factura
{
    public long FacturaId { get; set; }
    public long PedidoId { get; set; }
    public long ClienteId { get; set; }
    public string Numero { get; set; } = string.Empty;
    public DateTime Fecha { get; set; }
    public decimal Subtotal { get; set; }
    public decimal Impuesto { get; set; }
    public decimal Total { get; set; }
    public string Estado { get; set; } = string.Empty;
}
