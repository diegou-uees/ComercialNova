using ComercialNova.Application.DTOs.Inventario;
using ComercialNova.Application.DTOs.Pedidos;
using ComercialNova.Application.Exceptions;
using ComercialNova.Application.Interfaces;
using ComercialNova.Domain.Enums;
using Xunit;

namespace ComercialNova.Tests.Integration;

/// <summary>Escenarios obligatorios 1 a 11 contra PostgreSQL real con las funciones originales.</summary>
[Collection(ColeccionBaseDatos.Nombre)]
public sealed class FlujoPedidoTests : PruebaIntegracionBase
{
    public FlujoPedidoTests(BaseDatosPruebaFixture fixture) : base(fixture)
    {
    }

    private async Task<CrearPedidoRequest> SolicitudAsync(params (string Sku, int Cantidad)[] lineas)
    {
        var solicitud = new CrearPedidoRequest
        {
            ClienteId = await ClienteIdAsync("DEMO-CLI-001"),
            BodegaId = await BodegaIdAsync("Bodega Principal"),
            Observaciones = "Prueba de integracion"
        };

        foreach (var (sku, cantidad) in lineas)
        {
            solicitud.Lineas.Add(new LineaPedidoRequest { ProductoId = await ProductoIdAsync(sku), Cantidad = cantidad });
        }

        return solicitud;
    }

    private async Task PagarAsync(long pedidoId)
    {
        var (scope, pedidos) = await ServicioComoAsync<IPedidoService>(Vendedor);
        await using (scope)
        {
            await pedidos.ConfirmarPagoAsync(pedidoId,
                new PagarPedidoRequest { Metodo = MetodoPago.Efectivo, Referencia = "PRUEBA" }, CancellationToken.None);
        }
    }

    // 1. Registrar un pedido valido.
    [SkippableFact]
    public async Task Registra_pedido_valido_en_borrador_con_precios_de_la_base()
    {
        RequiereBase();
        var stockAntes = await StockAsync("NOVA-MON-002");
        var (scope, pedidos) = await ServicioComoAsync<IPedidoService>(Vendedora);
        await using var _ = scope;

        var pedido = await pedidos.CrearAsync(await SolicitudAsync(("NOVA-MON-002", 2), ("NOVA-SSD-001", 1)), CancellationToken.None);

        Assert.Equal("BORRADOR", pedido.Estado);
        Assert.Equal(2, pedido.Detalles.Count);
        Assert.Equal(279.00m, pedido.Detalles.Single(d => d.Sku == "NOVA-MON-002").PrecioUnitario);
        Assert.Equal("Monitor 27 pulgadas QHD", pedido.Detalles.Single(d => d.Sku == "NOVA-MON-002").DescripcionSnapshot);
        Assert.Equal(647.00m, pedido.Subtotal); // 2 x 279 + 89
        Assert.Equal(0m, pedido.Impuesto);     // IVA_PORCENTAJE no existe en el script original
        Assert.Equal(647.00m, pedido.Total);
        Assert.Equal(await UsuarioIdAsync(Vendedora), pedido.UsuarioId);
        Assert.Empty(pedido.Reservas);

        var stockDespues = await StockAsync("NOVA-MON-002");
        Assert.Equal(stockAntes.CantidadReservada, stockDespues.CantidadReservada); // registrar no reserva
        Assert.Equal(1L, await ConsultarAsync<long>(
            "SELECT count(*) FROM nova.auditoria WHERE entidad = 'PEDIDO' AND accion = 'CREAR' AND registro_id = @id",
            new { id = pedido.PedidoId }));
    }

    // 2. Rechazar un pedido con cantidades invalidas.
    [SkippableFact]
    public async Task Rechaza_pedido_con_cantidad_invalida_sin_escribir_en_la_base()
    {
        RequiereBase();
        var pedidosAntes = await ConsultarAsync<long>("SELECT count(*) FROM nova.pedido");
        var (scope, pedidos) = await ServicioComoAsync<IPedidoService>(Vendedora);
        await using var _ = scope;

        var ex = await Assert.ThrowsAsync<ValidacionException>(() =>
            pedidos.CrearAsync(SolicitudAsync(("NOVA-MOU-001", 0)).GetAwaiter().GetResult(), CancellationToken.None));

        Assert.Contains("Lineas[0].Cantidad", ex.Errores.Keys);
        Assert.Equal(pedidosAntes, await ConsultarAsync<long>("SELECT count(*) FROM nova.pedido"));
    }

    // 3. Confirmar una reserva con stock suficiente.
    [SkippableFact]
    public async Task Confirma_reserva_con_stock_suficiente()
    {
        RequiereBase();
        var pedidoId = await PedidoDemoAsync("DEMO-03"); // 1 x NOVA-SSD-001, stock 6
        var antes = await StockAsync("NOVA-SSD-001");
        var (scope, pedidos) = await ServicioComoAsync<IPedidoService>(Vendedora);
        await using var _ = scope;

        var pedido = await pedidos.ConfirmarReservaAsync(pedidoId, CancellationToken.None);

        Assert.Equal("RESERVADO", pedido.Estado);
        var reserva = Assert.Single(pedido.Reservas);
        Assert.Equal("ACTIVA", reserva.Estado);
        Assert.Equal(1, reserva.Cantidad);
        Assert.InRange((reserva.FechaVencimiento - reserva.FechaReserva).TotalMinutes, 29.9, 30.1); // RESERVA_MINUTOS = 30

        var despues = await StockAsync("NOVA-SSD-001");
        Assert.Equal(antes.CantidadReservada + 1, despues.CantidadReservada);
        Assert.Equal(antes.CantidadFisica, despues.CantidadFisica);
    }

    // 4. Rechazar una reserva sin stock suficiente, sin cambios parciales.
    [SkippableFact]
    public async Task Rechaza_reserva_sin_stock_sin_modificar_parcialmente_el_inventario()
    {
        RequiereBase();
        var (scope, pedidos) = await ServicioComoAsync<IPedidoService>(Vendedora);
        await using var _ = scope;

        // NOVA-MOU-001 (producto_id 5) se reserva primero; NOVA-SSD-001 (producto_id 8) falla despues: 7 > 6.
        var pedido = await pedidos.CrearAsync(await SolicitudAsync(("NOVA-MOU-001", 1), ("NOVA-SSD-001", 7)), CancellationToken.None);
        var mouseAntes = await StockAsync("NOVA-MOU-001");
        var ssdAntes = await StockAsync("NOVA-SSD-001");

        var ex = await Assert.ThrowsAsync<StockInsuficienteException>(() =>
            pedidos.ConfirmarReservaAsync(pedido.PedidoId, CancellationToken.None));

        Assert.Equal("NOVA-SSD-001", ex.Sku);
        Assert.Equal(7, ex.CantidadSolicitada);
        Assert.Equal(6, ex.CantidadDisponible);
        Assert.Equal("BORRADOR", await EstadoPedidoAsync(pedido.PedidoId)); // disponible para revision
        Assert.Equal(mouseAntes.CantidadReservada, (await StockAsync("NOVA-MOU-001")).CantidadReservada);
        Assert.Equal(ssdAntes.CantidadReservada, (await StockAsync("NOVA-SSD-001")).CantidadReservada);
        Assert.Equal(0L, await ConsultarAsync<long>(
            "SELECT count(*) FROM nova.reserva_inventario WHERE pedido_id = @id", new { id = pedido.PedidoId }));
    }

    // 5. Confirmar el pago de un pedido reservado.
    [SkippableFact]
    public async Task Confirma_pago_de_pedido_reservado()
    {
        RequiereBase();
        var pedidoId = await PedidoDemoAsync("DEMO-02"); // reservado por el script, 2 x NOVA-MON-001

        await PagarAsync(pedidoId);

        Assert.Equal("FACTURADO", await EstadoPedidoAsync(pedidoId));
        Assert.Equal(318.00m, await ConsultarAsync<decimal>("SELECT monto FROM nova.pago WHERE pedido_id = @pedidoId", new { pedidoId }));
        Assert.Equal("EFECTIVO", await ConsultarAsync<string>("SELECT metodo FROM nova.pago WHERE pedido_id = @pedidoId", new { pedidoId }));
        // Las reservas se conservan hasta la entrega.
        Assert.Equal(2, (await StockAsync("NOVA-MON-001")).CantidadReservada);
    }

    // 6a. Impedir pagar un pedido sin reserva.
    [SkippableFact]
    public async Task Impide_pagar_pedido_sin_reserva()
    {
        RequiereBase();
        var pedidoId = await PedidoDemoAsync("DEMO-03"); // BORRADOR

        await Assert.ThrowsAsync<EstadoInvalidoException>(() => PagarAsync(pedidoId));
        Assert.Equal(0L, await ConsultarAsync<long>("SELECT count(*) FROM nova.pago WHERE pedido_id = @pedidoId", new { pedidoId }));
    }

    // 6b. Impedir pagar con reserva expirada (aunque el job aun no haya corrido).
    [SkippableFact]
    public async Task Impide_pagar_pedido_con_reserva_vencida()
    {
        RequiereBase();
        var pedidoId = await PedidoDemoAsync("DEMO-02");
        await ExpirarReservasAsync(pedidoId);

        var ex = await Assert.ThrowsAsync<ConflictoException>(() => PagarAsync(pedidoId));

        Assert.Equal("RESERVA_NO_VIGENTE", ex.Codigo);
        Assert.Equal("RESERVADO", await EstadoPedidoAsync(pedidoId));
        Assert.Equal(0L, await ConsultarAsync<long>("SELECT count(*) FROM nova.factura WHERE pedido_id = @pedidoId", new { pedidoId }));
    }

    // 7. Generar correctamente la factura.
    [SkippableFact]
    public async Task Genera_factura_interna_coherente_con_el_pedido()
    {
        RequiereBase();
        var pedidoId = await PedidoDemoAsync("DEMO-02");
        await PagarAsync(pedidoId);

        var (scope, facturas) = await ServicioComoAsync<IFacturaService>(Vendedor);
        await using var _ = scope;
        var porPedido = await facturas.ObtenerPorPedidoAsync(pedidoId, CancellationToken.None);
        var porId = await facturas.ObtenerAsync(porPedido.FacturaId, CancellationToken.None);

        Assert.Equal($"INT-{pedidoId:D10}", porPedido.Numero);
        Assert.Equal(318.00m, porPedido.Subtotal);
        Assert.Equal(0m, porPedido.Impuesto);
        Assert.Equal(318.00m, porPedido.Total);
        Assert.Equal("EMITIDA", porPedido.Estado);
        var linea = Assert.Single(porPedido.Detalles);
        Assert.Equal("NOVA-MON-001", linea.Sku);
        Assert.Equal(2, linea.Cantidad);
        Assert.Equal(159.00m, linea.PrecioUnitario);
        Assert.Equal(porPedido.FacturaId, porId.FacturaId);
        Assert.Equal(porPedido.Total, porPedido.Detalles.Sum(d => d.Subtotal) + porPedido.Impuesto);
    }

    // 8. Entregar productos y actualizar el stock fisico.
    [SkippableFact]
    public async Task Entrega_descuenta_stock_fisico_y_consume_reservas()
    {
        RequiereBase();
        var pedidoId = await PedidoDemoAsync("DEMO-02");
        await PagarAsync(pedidoId);
        var antes = await StockAsync("NOVA-MON-001"); // fisico 8, reservado 2

        var (scope, pedidos) = await ServicioComoAsync<IPedidoService>(Bodeguero);
        await using var _ = scope;
        var pedido = await pedidos.EntregarAsync(pedidoId, CancellationToken.None);

        var despues = await StockAsync("NOVA-MON-001");
        Assert.Equal("ENTREGADO", pedido.Estado);
        Assert.Equal(antes.CantidadFisica - 2, despues.CantidadFisica);
        Assert.Equal(antes.CantidadReservada - 2, despues.CantidadReservada);
        Assert.Equal(antes.CantidadDisponible, despues.CantidadDisponible);
        Assert.All(pedido.Reservas, r => Assert.Equal("CONSUMIDA", r.Estado));
        await AfirmarInventarioNoNegativoAsync();
    }

    // 9. Verificar que la entrega registre el Kardex.
    [SkippableFact]
    public async Task Entrega_registra_salida_en_kardex()
    {
        RequiereBase();
        var pedidoId = await PedidoDemoAsync("DEMO-02");
        await PagarAsync(pedidoId);
        var (scope, pedidos) = await ServicioComoAsync<IPedidoService>(Bodeguero);
        await using (scope)
        {
            await pedidos.EntregarAsync(pedidoId, CancellationToken.None);
        }

        var (scope2, inventario) = await ServicioComoAsync<IInventarioService>(Bodeguero);
        await using var _ = scope2;
        var kardex = await inventario.ConsultarKardexAsync(new MovimientoFiltro { PedidoId = pedidoId }, CancellationToken.None);

        var salida = Assert.Single(kardex.Items);
        Assert.Equal("SALIDA", salida.Tipo);
        Assert.Equal(2, salida.Cantidad);
        Assert.Equal("NOVA-MON-001", salida.Sku);
        Assert.Equal("ENTREGA PEDIDO", salida.Referencia);
        Assert.Equal(await UsuarioIdAsync(Bodeguero), salida.UsuarioId);
    }

    // 10. Cancelar un pedido y liberar sus reservas.
    [SkippableFact]
    public async Task Cancela_pedido_y_libera_reservas_sin_tocar_fisico()
    {
        RequiereBase();
        var pedidoId = await PedidoDemoAsync("DEMO-02");
        var antes = await StockAsync("NOVA-MON-001");

        var (scope, pedidos) = await ServicioComoAsync<IPedidoService>(Vendedor);
        await using var _ = scope;
        var pedido = await pedidos.CancelarAsync(pedidoId, CancellationToken.None);

        var despues = await StockAsync("NOVA-MON-001");
        Assert.Equal("CANCELADO", pedido.Estado);
        Assert.All(pedido.Reservas, r => Assert.Equal("LIBERADA", r.Estado));
        Assert.Equal(antes.CantidadFisica, despues.CantidadFisica);
        Assert.Equal(antes.CantidadReservada - 2, despues.CantidadReservada);
        Assert.Equal(0L, await ConsultarAsync<long>(
            "SELECT count(*) FROM nova.movimiento_inventario WHERE pedido_id = @pedidoId", new { pedidoId }));
    }

    // 11. Vencer una reserva pendiente de pago.
    [SkippableFact]
    public async Task Vence_reserva_pendiente_de_pago_y_libera_stock()
    {
        RequiereBase();
        var pedidoId = await PedidoDemoAsync("DEMO-02");
        await ExpirarReservasAsync(pedidoId);

        var (scope, vencimiento) = await ServicioComoAsync<IVencimientoReservasService>(Vendedor);
        await using (scope)
        {
            var vencidos = await vencimiento.VencerPendientesAsync(100, 1, CancellationToken.None);
            Assert.Equal(1, vencidos);
        }

        Assert.Equal("RESERVA_VENCIDA", await EstadoPedidoAsync(pedidoId));
        Assert.Equal(0, (await StockAsync("NOVA-MON-001")).CantidadReservada);
        Assert.Equal("VENCIDA", await ConsultarAsync<string>(
            "SELECT estado FROM nova.reserva_inventario WHERE pedido_id = @pedidoId", new { pedidoId }));

        // nova.confirmar_reserva acepta RESERVA_VENCIDA, pero la reserva vencida sigue ligada al detalle
        // (UNIQUE detalle_id en reserva_inventario): PostgreSQL responde 23505. Se verifica el comportamiento real.
        var (scope2, pedidos) = await ServicioComoAsync<IPedidoService>(Vendedor);
        await using var _ = scope2;
        var ex = await Assert.ThrowsAsync<ConflictoException>(() => pedidos.ConfirmarReservaAsync(pedidoId, CancellationToken.None));
        Assert.Equal("RESERVA_NO_RENOVABLE", ex.Codigo);
        Assert.Equal(0, (await StockAsync("NOVA-MON-001")).CantidadReservada);
        Assert.Equal("RESERVA_VENCIDA", await EstadoPedidoAsync(pedidoId));
        await AfirmarInventarioNoNegativoAsync();
    }
}
