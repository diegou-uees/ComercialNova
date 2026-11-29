using ComercialNova.Application.DTOs.Comunes;

namespace ComercialNova.Application.DTOs.Pedidos;

/// <summary>Cabecera de pedido para listados.</summary>
public sealed class PedidoResumenDto
{
    public long PedidoId { get; set; }
    public DateTime Fecha { get; set; }
    public string Estado { get; set; } = string.Empty;
    public long ClienteId { get; set; }
    public string Cliente { get; set; } = string.Empty;
    public long BodegaId { get; set; }
    public string Bodega { get; set; } = string.Empty;
    public long UsuarioId { get; set; }
    public string Usuario { get; set; } = string.Empty;
    public decimal Subtotal { get; set; }
    public decimal Impuesto { get; set; }
    public decimal Total { get; set; }
    public string? Observaciones { get; set; }
}

/// <summary>Pedido con detalle, reservas, pago y factura.</summary>
public sealed class PedidoDto
{
    public long PedidoId { get; set; }
    public DateTime Fecha { get; set; }
    public string Estado { get; set; } = string.Empty;
    public long ClienteId { get; set; }
    public string Cliente { get; set; } = string.Empty;
    public long BodegaId { get; set; }
    public string Bodega { get; set; } = string.Empty;
    public long UsuarioId { get; set; }
    public string Usuario { get; set; } = string.Empty;
    public decimal Subtotal { get; set; }
    public decimal Impuesto { get; set; }
    public decimal Total { get; set; }
    public string? Observaciones { get; set; }
    public IReadOnlyList<DetallePedidoDto> Detalles { get; set; } = Array.Empty<DetallePedidoDto>();
    public IReadOnlyList<ReservaDto> Reservas { get; set; } = Array.Empty<ReservaDto>();
    public PagoDto? Pago { get; set; }
    public long? FacturaId { get; set; }
}

public sealed class DetallePedidoDto
{
    public long DetalleId { get; set; }
    public long ProductoId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string DescripcionSnapshot { get; set; } = string.Empty;
    public int Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }
    public decimal Subtotal { get; set; }
}

public sealed class ReservaDto
{
    public long ReservaId { get; set; }
    public long DetalleId { get; set; }
    public long ProductoId { get; set; }
    public long BodegaId { get; set; }
    public int Cantidad { get; set; }
    public DateTime FechaReserva { get; set; }
    public DateTime FechaVencimiento { get; set; }
    public string Estado { get; set; } = string.Empty;
}

public sealed class PagoDto
{
    public long PagoId { get; set; }
    public DateTime Fecha { get; set; }
    public decimal Monto { get; set; }
    public string Metodo { get; set; } = string.Empty;
    public string? Referencia { get; set; }
    public string Estado { get; set; } = string.Empty;
}

/// <summary>Filtros de <c>GET /api/pedidos</c>.</summary>
public sealed class PedidoFiltro : PaginacionQuery
{
    /// <summary>BORRADOR, RESERVADO, RESERVA_VENCIDA, PAGADO, FACTURADO, ENTREGADO o CANCELADO.</summary>
    public string? Estado { get; set; }
    public long? ClienteId { get; set; }
    public long? BodegaId { get; set; }
    public DateTimeOffset? Desde { get; set; }
    public DateTimeOffset? Hasta { get; set; }
}
