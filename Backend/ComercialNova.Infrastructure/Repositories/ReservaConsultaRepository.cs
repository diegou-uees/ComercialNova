using ComercialNova.Application.DTOs.Inventario;
using ComercialNova.Application.Interfaces;
using ComercialNova.Infrastructure.Data;
using Dapper;

namespace ComercialNova.Infrastructure.Repositories;

/// <summary>Consultas de solo lectura sobre <c>nova.reserva_inventario</c> con su pedido, cliente, producto y bodega.</summary>
public sealed class ReservaConsultaRepository(BaseDatos db) : IReservaConsultaRepository
{
    private const string Origen = """
        FROM nova.reserva_inventario r
        JOIN nova.pedido p ON p.pedido_id=r.pedido_id
        JOIN nova.cliente c ON c.cliente_id=p.cliente_id
        JOIN nova.producto pr ON pr.producto_id=r.producto_id
        JOIN nova.detalle_pedido d ON d.detalle_id=r.detalle_id
        JOIN nova.bodega b ON b.bodega_id=r.bodega_id
        WHERE (CAST(@Busqueda AS text) IS NULL OR strpos(lower(concat_ws(' ',p.pedido_id,c.nombre_razon_social,pr.sku,pr.nombre,d.descripcion_snapshot)),lower(@Busqueda))>0)
          AND (CAST(@BodegaId AS bigint) IS NULL OR r.bodega_id=@BodegaId)
          AND (CAST(@Desde AS timestamptz) IS NULL OR r.fecha_reserva>=@Desde)
          AND (CAST(@Hasta AS timestamptz) IS NULL OR r.fecha_reserva<@Hasta)
        """;

    private const string Columnas = """
        SELECT r.reserva_id, r.pedido_id, p.estado AS estado_pedido,
        c.nombre_razon_social AS cliente, pr.sku, d.descripcion_snapshot AS producto,
        r.cantidad, b.nombre AS bodega, r.fecha_reserva, r.fecha_vencimiento, r.estado,
        EXISTS(SELECT 1 FROM nova.pago pa WHERE pa.pedido_id=p.pedido_id AND pa.estado='CONFIRMADO') AS pagado
        """;

    private const string FiltroEstado = " AND (CAST(@Estado AS text) IS NULL OR r.estado=@Estado) ";

    public Task<string> ListarJsonAsync(ReservaFiltro f, CancellationToken ct) =>
        db.ConsultarAsync(async c =>
        {
            // Una sola sentencia: filas y contadores comparten la misma instantánea.
            var sql = "WITH base AS (" + Columnas + " " + Origen + "), pagina AS (SELECT * FROM base WHERE (CAST(@Estado AS text) IS NULL OR estado=@Estado) ORDER BY fecha_reserva DESC,reserva_id DESC LIMIT @Tamano OFFSET @Offset) SELECT jsonb_build_object('items',COALESCE((SELECT jsonb_agg(to_jsonb(pagina) ORDER BY fecha_reserva DESC,reserva_id DESC) FROM pagina),'[]'::jsonb),'conteo',COALESCE((SELECT jsonb_object_agg(estado,n) FROM (SELECT estado,count(*) n FROM base GROUP BY estado) s),'{}'::jsonb),'total',(SELECT count(*) FROM base WHERE (CAST(@Estado AS text) IS NULL OR estado=@Estado)))::text";
            return await c.QuerySingleAsync<string>(db.Comando(sql, Parametros(f), ct));
        }, ct);

    public Task<IReadOnlyList<ReservaFila>> ExportarAsync(ReservaFiltro f, int limite, CancellationToken ct) =>
        db.ConsultarAsync<IReadOnlyList<ReservaFila>>(async c =>
        {
            var sql = Columnas + " " + Origen + FiltroEstado + " ORDER BY r.fecha_reserva DESC,r.reserva_id DESC LIMIT @Limite";
            var parametros = new DynamicParameters(Parametros(f));
            parametros.Add("Limite", limite);
            return (await c.QueryAsync<ReservaFila>(db.Comando(sql, parametros, ct))).ToList();
        }, ct);

    private static object Parametros(ReservaFiltro f) => new
    {
        Busqueda = string.IsNullOrWhiteSpace(f.Busqueda) ? null : f.Busqueda.Trim(),
        f.BodegaId,
        Desde = f.Desde?.UtcDateTime,
        Hasta = f.Hasta?.UtcDateTime,
        f.Estado,
        Offset = (long)(f.Pagina - 1) * f.Tamano,
        f.Tamano
    };
}
