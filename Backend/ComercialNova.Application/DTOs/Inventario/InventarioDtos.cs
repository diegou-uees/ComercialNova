using ComercialNova.Application.DTOs.Comunes;

namespace ComercialNova.Application.DTOs.Inventario;

/// <summary>Fila de la vista <c>nova.v_stock</c>.</summary>
public sealed class StockDto
{
    public long ProductoId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public long BodegaId { get; set; }
    public string Bodega { get; set; } = string.Empty;
    public int CantidadFisica { get; set; }
    public int CantidadReservada { get; set; }
    public int CantidadDisponible { get; set; }
}

/// <summary>Filtros de <c>GET /api/inventario</c>.</summary>
public sealed class StockFiltro : PaginacionQuery
{
    public long? ProductoId { get; set; }
    public long? BodegaId { get; set; }
    public string? Sku { get; set; }

    /// <summary>Si es true, solo devuelve filas con disponible mayor que cero.</summary>
    public bool SoloDisponibles { get; set; }
}

/// <summary>Movimiento del Kardex (<c>nova.movimiento_inventario</c>).</summary>
public sealed class MovimientoInventarioDto
{
    public long MovimientoId { get; set; }
    public long ProductoId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string Producto { get; set; } = string.Empty;
    public long BodegaId { get; set; }
    public string Bodega { get; set; } = string.Empty;
    public long? PedidoId { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public int Cantidad { get; set; }
    public DateTime Fecha { get; set; }
    public long? UsuarioId { get; set; }
    public string? Usuario { get; set; }
    public string? Referencia { get; set; }
    public string? Observaciones { get; set; }
}

/// <summary>Filtros de <c>GET /api/inventario/movimientos</c>.</summary>
public sealed class MovimientoFiltro : PaginacionQuery
{
    public long? ProductoId { get; set; }
    public long? BodegaId { get; set; }
    public long? PedidoId { get; set; }

    /// <summary>ENTRADA, SALIDA, AJUSTE_POS o AJUSTE_NEG.</summary>
    public string? Tipo { get; set; }

    /// <summary>Fecha inicial inclusiva (ISO 8601 con zona horaria).</summary>
    public DateTimeOffset? Desde { get; set; }

    /// <summary>Fecha final exclusiva.</summary>
    public DateTimeOffset? Hasta { get; set; }
}
