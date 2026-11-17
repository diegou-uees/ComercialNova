namespace ComercialNova.Domain.Entities;

/// <summary>Tabla <c>nova.movimiento_inventario</c> (Kardex). Solo la escriben las funciones PostgreSQL.</summary>
public sealed class MovimientoInventario
{
    public long MovimientoId { get; set; }
    public long ProductoId { get; set; }
    public long BodegaId { get; set; }
    public long? PedidoId { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public int Cantidad { get; set; }
    public DateTime Fecha { get; set; }
    public long? UsuarioId { get; set; }
    public string? Referencia { get; set; }
    public string? Observaciones { get; set; }
}
