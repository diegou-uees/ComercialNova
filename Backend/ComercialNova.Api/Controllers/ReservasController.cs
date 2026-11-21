using System.ComponentModel.DataAnnotations;
using System.Text;
using ComercialNova.Infrastructure.Data;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ComercialNova.Api.Controllers;

[ApiController, Authorize, Route("api/inventario/reservas")]
public sealed class ReservasController(BaseDatos db) : ControllerBase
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
    private const string Estado = " AND (CAST(@Estado AS text) IS NULL OR r.estado=@Estado) ";
    private static bool Valido(Filtro f) => (f.Estado is null or "ACTIVA" or "CONSUMIDA" or "LIBERADA" or "VENCIDA") && (f.Desde is null || f.Hasta is null || f.Desde < f.Hasta);
    private static object Args(Filtro f) => new { Busqueda=string.IsNullOrWhiteSpace(f.Busqueda)?null:f.Busqueda.Trim(), f.BodegaId, Desde=f.Desde?.UtcDateTime, Hasta=f.Hasta?.UtcDateTime, f.Estado, Offset=(long)(f.Pagina-1)*f.Tamano, f.Tamano };
    [HttpGet]
    public async Task<IActionResult> Listar([FromQuery] Filtro f, CancellationToken ct)
    {
        if (!Valido(f)) return BadRequest(new { detail="Estado o rango de fechas inválido." });
        var resultado=await db.ConsultarAsync(async c => {
            // Una sola sentencia: filas y contadores comparten la misma instantánea.
            var sql="WITH base AS ("+Columnas+" "+Origen+"), pagina AS (SELECT * FROM base WHERE (CAST(@Estado AS text) IS NULL OR estado=@Estado) ORDER BY fecha_reserva DESC,reserva_id DESC LIMIT @Tamano OFFSET @Offset) SELECT jsonb_build_object('items',COALESCE((SELECT jsonb_agg(to_jsonb(pagina) ORDER BY fecha_reserva DESC,reserva_id DESC) FROM pagina),'[]'::jsonb),'conteo',COALESCE((SELECT jsonb_object_agg(estado,n) FROM (SELECT estado,count(*) n FROM base GROUP BY estado) s),'{}'::jsonb),'total',(SELECT count(*) FROM base WHERE (CAST(@Estado AS text) IS NULL OR estado=@Estado)))::text";
            return await c.QuerySingleAsync<string>(db.Comando(sql,Args(f),ct));
        },ct);
        return Content(resultado,"application/json");
    }
    [HttpGet("csv")]
    public async Task<IActionResult> Exportar([FromQuery] Filtro f,CancellationToken ct)
    {
        if (!Valido(f)) return BadRequest(new {detail="Estado o rango de fechas inválido."});
        var filas=await db.ConsultarAsync(async c => (await c.QueryAsync<Fila>(db.Comando(Columnas+" "+Origen+Estado+" ORDER BY r.fecha_reserva DESC,r.reserva_id DESC LIMIT 10001",Args(f),ct))).ToList(),ct);
        if(filas.Count>10000) return BadRequest(new {detail="Reduzca los filtros a un máximo de 10000 reservas."});
        var csv=new StringBuilder("Reserva;Pedido;Cliente;SKU;Producto;Cantidad;Bodega;Fecha UTC;Vence UTC;Estado;Estado pedido;Pagado\r\n");
        foreach(var r in filas) csv.AppendLine(string.Join(";",new object?[]{r.ReservaId,r.PedidoId,r.Cliente,r.Sku,r.Producto,r.Cantidad,r.Bodega,r.FechaReserva.ToString("O"),r.FechaVencimiento.ToString("O"),r.Estado,r.EstadoPedido,r.Pagado}.Select(Celda)));
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray(),"text/csv; charset=utf-8","reservas.csv");
    }
    private static string Celda(object? v) { var s=Convert.ToString(v,System.Globalization.CultureInfo.InvariantCulture)??""; if(s.TrimStart().StartsWith('=')||s.TrimStart().StartsWith('+')||s.TrimStart().StartsWith('-')||s.TrimStart().StartsWith('@')||s.StartsWith('\t')||s.StartsWith('\r')||s.StartsWith('\n')) s="'"+s; return "\""+s.Replace("\"","\"\"")+"\""; }
    public sealed class Filtro {
        [StringLength(200)] public string? Busqueda {get;set;}
        [Range(typeof(long), "1", "9223372036854775807")] public long? BodegaId {get;set;}
        public DateTimeOffset? Desde {get;set;}
        public DateTimeOffset? Hasta {get;set;}
        public string? Estado {get;set;}
        [Range(1,10000000)] public int Pagina {get;set;}=1;
        [Range(1,100)] public int Tamano {get;set;}=20;
    }
    public sealed class Fila {
        public long ReservaId {get;set;} public long PedidoId {get;set;}
        public string Cliente {get;set;}=""; public string Sku {get;set;}=""; public string Producto {get;set;}="";
        public int Cantidad {get;set;} public string Bodega {get;set;}="";
        public DateTime FechaReserva {get;set;} public DateTime FechaVencimiento {get;set;}
        public string Estado {get;set;}=""; public string EstadoPedido {get;set;}=""; public bool Pagado {get;set;}
    }
}
