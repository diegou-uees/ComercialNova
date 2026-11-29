using ComercialNova.Application.Exceptions;
using ComercialNova.Application.Interfaces;
using ComercialNova.Infrastructure.Data;
using Dapper;

namespace ComercialNova.Infrastructure.Repositories;

/// <summary>
/// Invoca las funciones transaccionales existentes. Cada llamada se ejecuta en una transaccion explicita
/// junto con su registro de auditoria; si la funcion falla, se revierte todo y no hay cambios parciales.
/// Este repositorio no contiene ninguna sentencia que modifique existencias.
/// </summary>
public sealed class OperacionesPedidoRepository : IOperacionesPedidoRepository
{
    private readonly BaseDatos _db;

    public OperacionesPedidoRepository(BaseDatos db) => _db = db;

    public async Task ConfirmarReservaAsync(long pedidoId, long usuarioId, CancellationToken ct)
    {
        try
        {
            await _db.EnTransaccionAsync(async (cn, tx) =>
            {
                await cn.ExecuteAsync(_db.Comando("SELECT nova.confirmar_reserva(@PedidoId)", new { PedidoId = pedidoId }, ct, tx));
                await AuditoriaSql.RegistrarAsync(_db, cn, tx, usuarioId, pedidoId, "RESERVAR", new { pedidoId }, ct);
            }, ct);
        }
        catch (StockInsuficienteException ex) when (!ex.TieneDetalle)
        {
            // La transaccion ya se revirtio; se consulta el disponible actual para informar al usuario.
            throw await EnriquecerAsync(ex, pedidoId, ct);
        }
    }

    public Task<long> ConfirmarPagoAsync(long pedidoId, string metodo, string? referencia, long usuarioId, CancellationToken ct) =>
        _db.EnTransaccionAsync(async (cn, tx) =>
        {
            var facturaId = await cn.ExecuteScalarAsync<long>(_db.Comando(
                "SELECT nova.confirmar_pago(@PedidoId, @Metodo::varchar, @Referencia::varchar)",
                new { PedidoId = pedidoId, Metodo = metodo, Referencia = referencia }, ct, tx));
            await AuditoriaSql.RegistrarAsync(_db, cn, tx, usuarioId, pedidoId, "PAGAR",
                new { pedidoId, metodo, facturaId, simulado = true }, ct);
            return facturaId;
        }, ct);

    public Task EntregarAsync(long pedidoId, long usuarioId, CancellationToken ct) =>
        _db.EnTransaccionAsync(async (cn, tx) =>
        {
            await cn.ExecuteAsync(_db.Comando("SELECT nova.entregar_pedido(@PedidoId, @UsuarioId)",
                new { PedidoId = pedidoId, UsuarioId = usuarioId }, ct, tx));
            await AuditoriaSql.RegistrarAsync(_db, cn, tx, usuarioId, pedidoId, "ENTREGAR", new { pedidoId }, ct);
        }, ct);

    public Task CancelarAsync(long pedidoId, long usuarioId, CancellationToken ct) =>
        _db.EnTransaccionAsync(async (cn, tx) =>
        {
            await cn.ExecuteAsync(_db.Comando("SELECT nova.cancelar_pedido_no_pagado(@PedidoId)", new { PedidoId = pedidoId }, ct, tx));
            await AuditoriaSql.RegistrarAsync(_db, cn, tx, usuarioId, pedidoId, "CANCELAR", new { pedidoId }, ct);
        }, ct);

    public Task<int> VencerReservasAsync(int limite, CancellationToken ct) =>
        _db.EnTransaccionAsync((cn, tx) => cn.ExecuteScalarAsync<int>(_db.Comando(
            "SELECT nova.vencer_reservas(@Limite)", new { Limite = limite }, ct, tx)), ct);

    private async Task<StockInsuficienteException> EnriquecerAsync(StockInsuficienteException original, long pedidoId, CancellationToken ct)
    {
        try
        {
            var info = await _db.ConsultarAsync(cn => cn.QuerySingleOrDefaultAsync<InfoStock>(_db.Comando("""
                SELECT p.sku, p.nombre,
                       (SELECT d.cantidad FROM nova.detalle_pedido d
                         WHERE d.pedido_id = @PedidoId AND d.producto_id = p.producto_id) AS cantidad_solicitada,
                       COALESCE(e.cantidad_fisica - e.cantidad_reservada, 0) AS cantidad_disponible
                FROM nova.producto p
                LEFT JOIN nova.existencia e ON e.producto_id = p.producto_id AND e.bodega_id = @BodegaId
                WHERE p.producto_id = @ProductoId
                """, new { PedidoId = pedidoId, original.ProductoId, original.BodegaId }, ct)), ct);

            return info is null
                ? original
                : new StockInsuficienteException(original.ProductoId, original.BodegaId, info.Sku, info.Nombre,
                    info.CantidadSolicitada, info.CantidadDisponible, original.InnerException);
        }
        catch (AplicacionException)
        {
            // Si la consulta auxiliar falla, se informa el error original sin detalle.
            return original;
        }
    }

    private sealed class InfoStock
    {
        public string Sku { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public int? CantidadSolicitada { get; set; }
        public int CantidadDisponible { get; set; }
    }
}
