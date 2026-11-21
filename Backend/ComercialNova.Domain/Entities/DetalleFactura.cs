namespace ComercialNova.Domain.Entities;

/// <summary>Tabla <c>nova.detalle_factura</c>.</summary>
public sealed class DetalleFactura
{
    public long DetalleFacturaId { get; set; }
    public long FacturaId { get; set; }
    public long ProductoId { get; set; }
    public string DescripcionSnapshot { get; set; } = string.Empty;
    public int Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }
    public decimal Subtotal { get; set; }
}
