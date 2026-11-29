using ComercialNova.Application.DTOs.Inventario;
using ComercialNova.Application.Interfaces;
using ComercialNova.Application.Exceptions;
using ComercialNova.Infrastructure.Data;
using Dapper;
using Npgsql;
namespace ComercialNova.Infrastructure.Repositories;
public sealed class MovimientoManualRepository(BaseDatos db):IMovimientoManualRepository
{
 public Task<IReadOnlyList<MovimientoInventarioDto>> ExportarAsync(MovimientoFiltro f,CancellationToken ct) => db.ConsultarAsync<IReadOnlyList<MovimientoInventarioDto>>(async c => (await c.QueryAsync<MovimientoInventarioDto>(db.Comando("""
 SELECT m.movimiento_id,m.producto_id,p.sku,p.nombre AS producto,m.bodega_id,b.nombre AS bodega,m.pedido_id,m.tipo,m.cantidad,m.fecha,m.usuario_id,u.nombre AS usuario,m.referencia,m.observaciones
 FROM nova.movimiento_inventario m JOIN nova.producto p USING(producto_id) JOIN nova.bodega b USING(bodega_id) LEFT JOIN nova.usuario u ON u.usuario_id=m.usuario_id
 WHERE (@ProductoId::bigint IS NULL OR m.producto_id=@ProductoId) AND (@BodegaId::bigint IS NULL OR m.bodega_id=@BodegaId) AND (@PedidoId::bigint IS NULL OR m.pedido_id=@PedidoId) AND (@Tipo::text IS NULL OR m.tipo=@Tipo) AND (@Desde::timestamptz IS NULL OR m.fecha>=@Desde) AND (@Hasta::timestamptz IS NULL OR m.fecha<@Hasta)
 ORDER BY m.fecha DESC,m.movimiento_id DESC LIMIT 10001
 """,new {f.ProductoId,f.BodegaId,f.PedidoId,f.Tipo,Desde=f.Desde?.UtcDateTime,Hasta=f.Hasta?.UtcDateTime},ct))).AsList(),ct);
 public async Task<long> RegistrarAsync(MovimientoManual m,long actor,CancellationToken ct)
 {
  try { return await db.EnTransaccionAsync((c,t)=>c.ExecuteScalarAsync<long>(db.Comando("SELECT nova.registrar_movimiento(@ProductoId,@BodegaId,@Tipo,@Cantidad,@actor,@Referencia,@Motivo)",new {m.ProductoId,m.BodegaId,m.Tipo,m.Cantidad,actor,m.Referencia,m.Motivo},ct,t)),ct); }
  catch(PostgresException e) when(e.SqlState=="P0001")
  {
   throw e.MessageText switch {
    "MOVIMIENTO_STOCK_INSUFICIENTE" => new ConflictoException("MOVIMIENTO_STOCK_INSUFICIENTE","La salida supera el stock disponible; no se pueden afectar reservas."),
    "MOVIMIENTO_DATOS_INACTIVOS" => new ConflictoException("DATOS_INACTIVOS","Producto o bodega inexistente o inactivo."),
    "MOVIMIENTO_INVALIDO" => new ValidacionException("movimiento","Cantidad, tipo o motivo inválido."),
    "MOVIMIENTO_NO_AUTORIZADO" => new NoAutenticadoException(),
    _ => e
   };
  }
 }
}
