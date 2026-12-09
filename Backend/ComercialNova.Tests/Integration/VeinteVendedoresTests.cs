using System.Diagnostics;
using ComercialNova.Application.DTOs.Pedidos;
using ComercialNova.Application.Exceptions;
using ComercialNova.Application.Interfaces;
using Xunit;
using Xunit.Abstractions;

namespace ComercialNova.Tests.Integration;

/// <summary>
/// Pregunta 1 de la defensa: veinte vendedores intentan vender al mismo tiempo el ultimo producto disponible.
/// Cada vendedor tiene su propio pedido, su propio scope y su propia conexion; todos confirman la reserva a la vez.
/// </summary>
[Collection(ColeccionBaseDatos.Nombre)]
public sealed class VeinteVendedoresTests : PruebaIntegracionBase
{
    private const int Vendedores = 20;
    private const string Sku = "NOVA-LAP-001"; // 1 unidad en Bodega Principal en los datos de prueba
    private readonly ITestOutputHelper _salida;

    public VeinteVendedoresTests(BaseDatosPruebaFixture fixture, ITestOutputHelper salida) : base(fixture) => _salida = salida;

    [SkippableFact]
    public async Task Veinte_vendedores_piden_la_ultima_unidad_al_mismo_tiempo_y_solo_uno_la_reserva()
    {
        RequiereBase();
        Assert.Equal(1, (await StockAsync(Sku)).CantidadDisponible);
        var productoId = await ProductoIdAsync(Sku);
        var clienteId = await ClienteIdAsync("DEMO-CLI-001");
        var bodegaId = await BodegaIdAsync("Bodega Principal");

        // Cada vendedor registra su pedido de 1 unidad (registrar no reserva inventario).
        var intentos = new List<(int Numero, AsyncServiceScopeConServicio Vendedor, long PedidoId)>();
        for (var i = 1; i <= Vendedores; i++)
        {
            var (scope, servicio) = await ServicioComoAsync<IPedidoService>(i % 2 == 0 ? Vendedora : Vendedor);
            var pedido = await servicio.CrearAsync(new CrearPedidoRequest
            {
                ClienteId = clienteId,
                BodegaId = bodegaId,
                Observaciones = $"Vendedor {i} de {Vendedores}",
                Lineas = { new LineaPedidoRequest { ProductoId = productoId, Cantidad = 1 } }
            }, CancellationToken.None);
            intentos.Add((i, new AsyncServiceScopeConServicio(scope, servicio), pedido.PedidoId));
        }

        // Todos esperan la misma senal y confirman la reserva en el mismo instante.
        var salida = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var reloj = Stopwatch.StartNew();
        var tareas = intentos.Select(x => Task.Run(async () =>
        {
            await salida.Task;
            try
            {
                await x.Vendedor.Servicio.ConfirmarReservaAsync(x.PedidoId, CancellationToken.None);
                return (x.Numero, Error: (Exception?)null, Ms: reloj.ElapsedMilliseconds);
            }
            catch (Exception ex)
            {
                return (x.Numero, Error: ex, Ms: reloj.ElapsedMilliseconds);
            }
        })).ToArray();
        salida.SetResult();
        var resultados = await Task.WhenAll(tareas);

        foreach (var r in resultados.OrderBy(r => r.Ms))
        {
            _salida.WriteLine(r.Error is null
                ? $"Vendedor {r.Numero,2}: RESERVÓ la última unidad ({r.Ms} ms)"
                : $"Vendedor {r.Numero,2}: rechazado, {(r.Error as AplicacionException)?.Codigo ?? r.Error.GetType().Name} ({r.Ms} ms)");
        }

        var stock = await StockAsync(Sku);
        _salida.WriteLine($"Stock final {Sku}: físico {stock.CantidadFisica}, reservado {stock.CantidadReservada}, disponible {stock.CantidadDisponible}");

        foreach (var x in intentos)
        {
            await x.Vendedor.Scope.DisposeAsync();
        }

        Assert.Single(resultados, r => r.Error is null);
        Assert.All(resultados.Where(r => r.Error is not null), r => Assert.IsType<StockInsuficienteException>(r.Error));
        Assert.Equal(1, stock.CantidadReservada);
        Assert.Equal(0, stock.CantidadDisponible);
        await AfirmarInventarioNoNegativoAsync();
    }

    private sealed record AsyncServiceScopeConServicio(Microsoft.Extensions.DependencyInjection.AsyncServiceScope Scope, IPedidoService Servicio);
}
