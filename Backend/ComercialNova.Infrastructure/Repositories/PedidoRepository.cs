using System.Globalization;
using System.Text.Json;
using ComercialNova.Application.DTOs.Comunes;
using ComercialNova.Application.DTOs.Pedidos;
using ComercialNova.Application.Exceptions;
using ComercialNova.Application.Interfaces;
using ComercialNova.Domain.Entities;
using ComercialNova.Infrastructure.Data;
using Dapper;
using Npgsql;

namespace ComercialNova.Infrastructure.Repositories;

public sealed class PedidoRepository : IPedidoRepository
{
    private const string SeleccionCabecera = """
        SELECT pe.pedido_id, pe.fecha, pe.estado, pe.cliente_id, c.nombre_razon_social AS cliente,
               pe.bodega_id, b.nombre AS bodega, pe.usuario_id, u.nombre AS usuario,
               pe.subtotal, pe.impuesto, pe.total, pe.observaciones
        FROM nova.pedido pe
        JOIN nova.cliente c ON c.cliente_id = pe.cliente_id
        JOIN nova.bodega b ON b.bodega_id = pe.bodega_id
        JOIN nova.usuario u ON u.usuario_id = pe.usuario_id
        """;

    private const string FiltroListado = """
        WHERE (@Estado::text IS NULL OR pe.estado = @Estado)
          AND (@ClienteId::bigint IS NULL OR pe.cliente_id = @ClienteId)
          AND (@BodegaId::bigint IS NULL OR pe.bodega_id = @BodegaId)
          AND (@Desde::timestamptz IS NULL OR pe.fecha >= @Desde)
          AND (@Hasta::timestamptz IS NULL OR pe.fecha < @Hasta)
        """;

    private readonly BaseDatos _db;

    public PedidoRepository(BaseDatos db) => _db = db;

    public Task<long> CrearAsync(NuevoPedido pedido, CancellationToken ct) =>
        _db.EnTransaccionAsync(async (cn, tx) =>
        {
            var tasa = await ObtenerTasaImpuestoAsync(cn, tx, ct);

            // Se revalida dentro de la transaccion que cliente, bodega y usuario sigan activos.
            var pedidoId = await cn.ExecuteScalarAsync<long?>(_db.Comando("""
                INSERT INTO nova.pedido (cliente_id, usuario_id, bodega_id, observaciones)
                SELECT @ClienteId, @UsuarioId, @BodegaId, @Observaciones
                WHERE EXISTS (SELECT 1 FROM nova.cliente WHERE cliente_id = @ClienteId AND activo)
                  AND EXISTS (SELECT 1 FROM nova.bodega WHERE bodega_id = @BodegaId AND activa)
                  AND EXISTS (SELECT 1 FROM nova.usuario WHERE usuario_id = @UsuarioId AND activo)
                RETURNING pedido_id
                """, new { pedido.ClienteId, pedido.UsuarioId, pedido.BodegaId, pedido.Observaciones }, ct, tx));

            if (pedidoId is null)
            {
                throw new ConflictoException("DATOS_INACTIVOS",
                    "El cliente, la bodega o el usuario dejaron de estar activos durante el registro.");
            }

            // Precio y descripcion se copian de nova.producto en el mismo instante (snapshot).
            var insertadas = await cn.ExecuteAsync(_db.Comando("""
                INSERT INTO nova.detalle_pedido (pedido_id, producto_id, descripcion_snapshot, cantidad, precio_unitario)
                SELECT @PedidoId, p.producto_id, p.nombre, l.cantidad, p.precio
                FROM unnest(@ProductoIds::bigint[], @Cantidades::integer[]) AS l(producto_id, cantidad)
                JOIN nova.producto p ON p.producto_id = l.producto_id AND p.activo
                """, new
            {
                PedidoId = pedidoId.Value,
                ProductoIds = pedido.Lineas.Select(l => l.ProductoId).ToArray(),
                Cantidades = pedido.Lineas.Select(l => l.Cantidad).ToArray()
            }, ct, tx));

            if (insertadas != pedido.Lineas.Count)
            {
                throw new ConflictoException("PRODUCTO_INACTIVO",
                    "Uno o mas productos dejaron de estar activos durante el registro del pedido.");
            }

            await cn.ExecuteAsync(_db.Comando("""
                UPDATE nova.pedido pe
                SET subtotal = s.subtotal,
                    impuesto = round(s.subtotal * @Tasa / 100, 2)
                FROM (SELECT COALESCE(sum(subtotal), 0) AS subtotal
                      FROM nova.detalle_pedido WHERE pedido_id = @PedidoId) s
                WHERE pe.pedido_id = @PedidoId
                """, new { PedidoId = pedidoId.Value, Tasa = tasa }, ct, tx));

            await AuditoriaSql.RegistrarAsync(_db, cn, tx, pedido.UsuarioId, pedidoId.Value, "CREAR",
                new { pedido.ClienteId, pedido.BodegaId, lineas = pedido.Lineas.Count, tasaImpuesto = tasa }, ct);

            return pedidoId.Value;
        }, ct);

    public Task<Pedido?> ObtenerCabeceraAsync(long pedidoId, CancellationToken ct) =>
        _db.ConsultarAsync(cn => cn.QuerySingleOrDefaultAsync<Pedido>(_db.Comando("""
            SELECT pedido_id, cliente_id, usuario_id, bodega_id, fecha, estado, subtotal, impuesto, total, observaciones
            FROM nova.pedido WHERE pedido_id = @PedidoId
            """, new { PedidoId = pedidoId }, ct)), ct);

    public Task<PedidoDto?> ObtenerAsync(long pedidoId, CancellationToken ct) =>
        _db.ConsultarAsync(async cn =>
        {
            using var lector = await cn.QueryMultipleAsync(_db.Comando($"""
                {SeleccionCabecera} WHERE pe.pedido_id = @PedidoId;
                SELECT d.detalle_id, d.producto_id, p.sku, d.descripcion_snapshot, d.cantidad, d.precio_unitario, d.subtotal
                FROM nova.detalle_pedido d JOIN nova.producto p ON p.producto_id = d.producto_id
                WHERE d.pedido_id = @PedidoId ORDER BY d.detalle_id;
                SELECT reserva_id, detalle_id, producto_id, bodega_id, cantidad, fecha_reserva, fecha_vencimiento, estado
                FROM nova.reserva_inventario WHERE pedido_id = @PedidoId ORDER BY reserva_id;
                SELECT pago_id, fecha, monto, metodo, referencia, estado FROM nova.pago WHERE pedido_id = @PedidoId;
                SELECT factura_id FROM nova.factura WHERE pedido_id = @PedidoId;
                """, new { PedidoId = pedidoId }, ct));

            var pedido = await lector.ReadSingleOrDefaultAsync<PedidoDto>();
            var detalles = (await lector.ReadAsync<DetallePedidoDto>()).AsList();
            var reservas = (await lector.ReadAsync<ReservaDto>()).AsList();
            var pago = await lector.ReadSingleOrDefaultAsync<PagoDto>();
            var facturaId = await lector.ReadSingleOrDefaultAsync<long?>();

            if (pedido is null)
            {
                return null;
            }

            pedido.Detalles = detalles;
            pedido.Reservas = reservas;
            pedido.Pago = pago;
            pedido.FacturaId = facturaId;
            return pedido;
        }, ct);

    public Task<ResultadoPaginado<PedidoResumenDto>> ListarAsync(PedidoFiltro filtro, CancellationToken ct)
    {
        var parametros = new
        {
            filtro.Estado,
            filtro.ClienteId,
            filtro.BodegaId,
            Desde = SqlTexto.Utc(filtro.Desde),
            Hasta = SqlTexto.Utc(filtro.Hasta),
            Limite = filtro.TamanoPagina,
            filtro.Desplazamiento
        };

        return _db.ConsultarAsync(async cn =>
        {
            var total = await cn.ExecuteScalarAsync<long>(_db.Comando(
                $"SELECT count(*) FROM nova.pedido pe {FiltroListado}", parametros, ct));
            var items = await cn.QueryAsync<PedidoResumenDto>(_db.Comando(
                $"{SeleccionCabecera} {FiltroListado} ORDER BY pe.fecha DESC, pe.pedido_id DESC LIMIT @Limite OFFSET @Desplazamiento",
                parametros, ct));
            return new ResultadoPaginado<PedidoResumenDto>(items.AsList(), filtro.Pagina, filtro.TamanoPagina, total);
        }, ct);
    }

    /// <summary>
    /// Lee la clave opcional IVA_PORCENTAJE. Si no existe (caso del script original) el impuesto es 0.
    /// </summary>
    private async Task<decimal> ObtenerTasaImpuestoAsync(NpgsqlConnection cn, NpgsqlTransaction tx, CancellationToken ct)
    {
        var valor = await cn.ExecuteScalarAsync<string?>(_db.Comando(
            "SELECT valor FROM nova.parametro WHERE clave = @Clave",
            new { Clave = Parametro.IvaPorcentaje }, ct, tx));

        if (valor is null)
        {
            return 0m;
        }

        if (!decimal.TryParse(valor, NumberStyles.Number, CultureInfo.InvariantCulture, out var tasa) || tasa < 0 || tasa > 100)
        {
            throw new ConfiguracionException($"El parametro {Parametro.IvaPorcentaje} tiene un valor invalido.");
        }

        return tasa;
    }
}

internal static class AuditoriaSql
{
    public static Task RegistrarAsync(BaseDatos db, NpgsqlConnection cn, NpgsqlTransaction tx, long usuarioId,
        long pedidoId, string accion, object detalle, CancellationToken ct) =>
        RegistrarAsync(db, cn, tx, usuarioId, Domain.Entities.Auditoria.EntidadPedido, pedidoId, accion, detalle, ct);

    public static Task RegistrarAsync(BaseDatos db, NpgsqlConnection cn, NpgsqlTransaction tx, long usuarioId,
        string entidad, long registroId, string accion, object detalle, CancellationToken ct) =>
        cn.ExecuteAsync(db.Comando("""
            INSERT INTO nova.auditoria (usuario_id, entidad, registro_id, accion, detalle)
            VALUES (@UsuarioId, @Entidad, @RegistroId, @Accion, @Detalle::jsonb)
            """, new
        {
            UsuarioId = usuarioId,
            Entidad = entidad,
            RegistroId = registroId,
            Accion = accion,
            Detalle = JsonSerializer.Serialize(detalle)
        }, ct, tx));
}
