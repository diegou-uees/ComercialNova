using ComercialNova.Application.DTOs.Comunes;
using ComercialNova.Application.DTOs.Inventario;
using ComercialNova.Application.Interfaces;
using ComercialNova.Infrastructure.Data;
using Dapper;

namespace ComercialNova.Infrastructure.Repositories;

/// <summary>Solo lectura. Las existencias se modifican exclusivamente desde las funciones PostgreSQL.</summary>
public sealed class InventarioRepository : IInventarioRepository
{
    private const string FiltroStock = """
        WHERE (@ProductoId::bigint IS NULL OR v.producto_id = @ProductoId)
          AND (@BodegaId::bigint IS NULL OR v.bodega_id = @BodegaId)
          AND (@Sku::text IS NULL OR v.sku = @Sku)
          AND (NOT @SoloDisponibles OR v.cantidad_disponible > 0)
        """;

    private const string FiltroMovimientos = """
        WHERE (@ProductoId::bigint IS NULL OR m.producto_id = @ProductoId)
          AND (@BodegaId::bigint IS NULL OR m.bodega_id = @BodegaId)
          AND (@PedidoId::bigint IS NULL OR m.pedido_id = @PedidoId)
          AND (@Tipo::text IS NULL OR m.tipo = @Tipo)
          AND (@Desde::timestamptz IS NULL OR m.fecha >= @Desde)
          AND (@Hasta::timestamptz IS NULL OR m.fecha < @Hasta)
        """;

    private readonly BaseDatos _db;

    public InventarioRepository(BaseDatos db) => _db = db;

    public Task<ResultadoPaginado<StockDto>> ListarStockAsync(StockFiltro filtro, CancellationToken ct)
    {
        var parametros = new
        {
            filtro.ProductoId,
            filtro.BodegaId,
            Sku = string.IsNullOrWhiteSpace(filtro.Sku) ? null : filtro.Sku.Trim(),
            filtro.SoloDisponibles,
            Limite = filtro.TamanoPagina,
            filtro.Desplazamiento
        };

        return _db.ConsultarAsync(async cn =>
        {
            var total = await cn.ExecuteScalarAsync<long>(_db.Comando($"SELECT count(*) FROM nova.v_stock v {FiltroStock}", parametros, ct));
            var items = await cn.QueryAsync<StockDto>(_db.Comando($"""
                SELECT v.producto_id, v.sku, v.nombre, v.bodega_id, v.bodega,
                       v.cantidad_fisica, v.cantidad_reservada, v.cantidad_disponible
                FROM nova.v_stock v
                {FiltroStock}
                ORDER BY v.sku, v.bodega
                LIMIT @Limite OFFSET @Desplazamiento
                """, parametros, ct));
            return new ResultadoPaginado<StockDto>(items.AsList(), filtro.Pagina, filtro.TamanoPagina, total);
        }, ct);
    }

    public Task<ResultadoPaginado<MovimientoInventarioDto>> ListarMovimientosAsync(MovimientoFiltro filtro, CancellationToken ct)
    {
        var parametros = new
        {
            filtro.ProductoId,
            filtro.BodegaId,
            filtro.PedidoId,
            filtro.Tipo,
            Desde = SqlTexto.Utc(filtro.Desde),
            Hasta = SqlTexto.Utc(filtro.Hasta),
            Limite = filtro.TamanoPagina,
            filtro.Desplazamiento
        };

        return _db.ConsultarAsync(async cn =>
        {
            var total = await cn.ExecuteScalarAsync<long>(_db.Comando(
                $"SELECT count(*) FROM nova.movimiento_inventario m {FiltroMovimientos}", parametros, ct));
            var items = await cn.QueryAsync<MovimientoInventarioDto>(_db.Comando($"""
                SELECT m.movimiento_id, m.producto_id, p.sku, p.nombre AS producto, m.bodega_id, b.nombre AS bodega,
                       m.pedido_id, m.tipo, m.cantidad, m.fecha, m.usuario_id, u.nombre AS usuario,
                       m.referencia, m.observaciones
                FROM nova.movimiento_inventario m
                JOIN nova.producto p ON p.producto_id = m.producto_id
                JOIN nova.bodega b ON b.bodega_id = m.bodega_id
                LEFT JOIN nova.usuario u ON u.usuario_id = m.usuario_id
                {FiltroMovimientos}
                ORDER BY m.fecha DESC, m.movimiento_id DESC
                LIMIT @Limite OFFSET @Desplazamiento
                """, parametros, ct));
            return new ResultadoPaginado<MovimientoInventarioDto>(items.AsList(), filtro.Pagina, filtro.TamanoPagina, total);
        }, ct);
    }
}
