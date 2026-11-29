using ComercialNova.Application.DTOs.Facturas;
using ComercialNova.Application.Interfaces;
using ComercialNova.Infrastructure.Data;
using Dapper;

namespace ComercialNova.Infrastructure.Repositories;

public sealed class FacturaRepository : IFacturaRepository
{
    private readonly BaseDatos _db;

    public FacturaRepository(BaseDatos db) => _db = db;

    public Task<FacturaDto?> ObtenerAsync(long facturaId, CancellationToken ct) =>
        ObtenerPorCondicionAsync("f.factura_id = @Id", facturaId, ct);

    public Task<FacturaDto?> ObtenerPorPedidoAsync(long pedidoId, CancellationToken ct) =>
        ObtenerPorCondicionAsync("f.pedido_id = @Id", pedidoId, ct);

    // La condicion es una constante interna, nunca texto del usuario.
    private Task<FacturaDto?> ObtenerPorCondicionAsync(string condicion, long id, CancellationToken ct) =>
        _db.ConsultarAsync(async cn =>
        {
            using var lector = await cn.QueryMultipleAsync(_db.Comando($"""
                SELECT f.factura_id, f.pedido_id, f.cliente_id, c.nombre_razon_social AS cliente, c.identificacion,
                       f.numero, f.fecha, f.subtotal, f.impuesto, f.total, f.estado
                FROM nova.factura f
                JOIN nova.cliente c ON c.cliente_id = f.cliente_id
                WHERE {condicion};
                SELECT df.detalle_factura_id, df.producto_id, p.sku, df.descripcion_snapshot,
                       df.cantidad, df.precio_unitario, df.subtotal
                FROM nova.detalle_factura df
                JOIN nova.factura f ON f.factura_id = df.factura_id
                JOIN nova.producto p ON p.producto_id = df.producto_id
                WHERE {condicion}
                ORDER BY df.detalle_factura_id;
                """, new { Id = id }, ct));

            var factura = await lector.ReadSingleOrDefaultAsync<FacturaDto>();
            var detalles = (await lector.ReadAsync<DetalleFacturaDto>()).AsList();
            if (factura is not null)
            {
                factura.Detalles = detalles;
            }

            return factura;
        }, ct);
}
