namespace ComercialNova.Domain.Entities;

/// <summary>Tabla <c>nova.reserva_inventario</c>.</summary>
public sealed class ReservaInventario
{
    public long ReservaId { get; set; }
    public long PedidoId { get; set; }
    public long DetalleId { get; set; }
    public long ProductoId { get; set; }
    public long BodegaId { get; set; }
    public int Cantidad { get; set; }
    public DateTime FechaReserva { get; set; }
    public DateTime FechaVencimiento { get; set; }
    public string Estado { get; set; } = string.Empty;
}
