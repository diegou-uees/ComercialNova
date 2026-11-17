namespace ComercialNova.Domain.Entities;

/// <summary>Tabla <c>nova.detalle_pedido</c>. <see cref="Subtotal"/> es columna generada.</summary>
public sealed class DetallePedido
{
    public long DetalleId { get; set; }
    public long PedidoId { get; set; }
    public long ProductoId { get; set; }
    public string DescripcionSnapshot { get; set; } = string.Empty;
    public int Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }
    public decimal Subtotal { get; set; }
}
