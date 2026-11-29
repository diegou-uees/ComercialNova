using ComercialNova.Application.Exceptions;
using ComercialNova.Application.Interfaces;
using Dapper;
using Npgsql;
using Xunit;

namespace ComercialNova.Tests.Integration;

/// <summary>
/// Escenario 12: DEMO-04 y DEMO-05 piden la ultima unidad de NOVA-LAP-001 en Bodega Principal (stock 1).
/// Solo una reserva puede confirmarse y el inventario nunca queda negativo.
/// </summary>
[Collection(ColeccionBaseDatos.Nombre)]
public sealed class ConcurrenciaReservaTests : PruebaIntegracionBase
{
    public ConcurrenciaReservaTests(BaseDatosPruebaFixture fixture) : base(fixture)
    {
    }

    /// <summary>
    /// Version determinista con dos conexiones independientes: A reserva y mantiene la transaccion abierta;
    /// B queda bloqueada en la fila de existencia; cuando A confirma, B reevalua el disponible y falla.
    /// </summary>
    [SkippableFact]
    public async Task Dos_conexiones_compiten_por_la_ultima_unidad_y_solo_una_reserva()
    {
        RequiereBase();
        var pedidoA = await PedidoDemoAsync("DEMO-04");
        var pedidoB = await PedidoDemoAsync("DEMO-05");

        await using var conexionA = await AbrirAsync();
        await using var conexionB = await AbrirAsync();
        await using var txA = await conexionA.BeginTransactionAsync();
        await conexionA.ExecuteAsync("SELECT nova.confirmar_reserva(@id)", new { id = pedidoA }, txA);

        var tareaB = Task.Run(async () =>
        {
            await using var txB = await conexionB.BeginTransactionAsync();
            await conexionB.ExecuteAsync("SELECT nova.confirmar_reserva(@id)", new { id = pedidoB }, txB);
            await txB.CommitAsync();
        });

        // B debe estar esperando el bloqueo de fila que mantiene A.
        await Task.Delay(TimeSpan.FromSeconds(1));
        Assert.False(tareaB.IsCompleted, "La sesion B deberia estar bloqueada esperando a la sesion A.");

        await txA.CommitAsync();

        var error = await Assert.ThrowsAsync<PostgresException>(() => tareaB);
        Assert.Equal("P0001", error.SqlState);
        Assert.StartsWith("STOCK_INSUFICIENTE", error.MessageText);

        await AfirmarResultadoUnicoAsync(pedidoA, pedidoB);
    }

    /// <summary>Version a traves de la capa de aplicacion: dos solicitudes simultaneas con scopes y conexiones distintas.</summary>
    [SkippableFact]
    public async Task Dos_solicitudes_simultaneas_desde_la_aplicacion_confirman_una_sola_reserva()
    {
        RequiereBase();
        var pedidoA = await PedidoDemoAsync("DEMO-04");
        var pedidoB = await PedidoDemoAsync("DEMO-05");

        var (scopeA, servicioA) = await ServicioComoAsync<IPedidoService>(Vendedora);
        var (scopeB, servicioB) = await ServicioComoAsync<IPedidoService>(Vendedor);
        await using var _a = scopeA;
        await using var _b = scopeB;

        var salida = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task<Exception?> Intentar(IPedidoService servicio, long pedidoId)
        {
            await salida.Task;
            try
            {
                await servicio.ConfirmarReservaAsync(pedidoId, CancellationToken.None);
                return null;
            }
            catch (Exception ex)
            {
                return ex;
            }
        }

        var tareas = new[] { Task.Run(() => Intentar(servicioA, pedidoA)), Task.Run(() => Intentar(servicioB, pedidoB)) };
        salida.SetResult();
        var resultados = await Task.WhenAll(tareas);

        Assert.Single(resultados, r => r is null);
        var fallo = Assert.IsType<StockInsuficienteException>(Assert.Single(resultados, r => r is not null));
        Assert.Equal("NOVA-LAP-001", fallo.Sku);
        Assert.Equal(0, fallo.CantidadDisponible);

        await AfirmarResultadoUnicoAsync(pedidoA, pedidoB);
    }

    private async Task AfirmarResultadoUnicoAsync(long pedidoA, long pedidoB)
    {
        var estados = new[] { await EstadoPedidoAsync(pedidoA), await EstadoPedidoAsync(pedidoB) };
        Assert.Single(estados, e => e == "RESERVADO");
        Assert.Single(estados, e => e == "BORRADOR");

        var laptop = await StockAsync("NOVA-LAP-001");
        Assert.Equal(1, laptop.CantidadFisica);
        Assert.Equal(1, laptop.CantidadReservada);
        Assert.Equal(0, laptop.CantidadDisponible);

        Assert.Equal(1L, await ConsultarAsync<long>("""
            SELECT count(*) FROM nova.reserva_inventario
            WHERE pedido_id IN (@pedidoA, @pedidoB) AND estado = 'ACTIVA'
            """, new { pedidoA, pedidoB }));
        await AfirmarInventarioNoNegativoAsync();
    }
}
