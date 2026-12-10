using System.Text;
using System.Text.Json;
using ComercialNova.Application.DTOs.Inventario;
using ComercialNova.Application.Exceptions;
using ComercialNova.Application.Interfaces;
using Xunit;

namespace ComercialNova.Tests.Integration;

/// <summary>
/// La consulta de reservas pasó del controlador a <c>ReservaConsultaRepository</c>. Se prueba contra la base real
/// con una reserva creada por el flujo normal (pedido demo confirmado).
/// </summary>
[Collection(ColeccionBaseDatos.Nombre)]
public sealed class ReservaConsultaTests : PruebaIntegracionBase
{
    private static readonly CancellationToken Ct = CancellationToken.None;

    public ReservaConsultaTests(BaseDatosPruebaFixture fixture) : base(fixture) { }

    [SkippableFact]
    public async Task Reservas_se_listan_con_contadores_y_se_exportan_con_el_mismo_total()
    {
        RequiereBase();
        await CrearReservaAsync();
        var (scope, reservas) = await ServicioComoAsync<IReservaService>(Bodeguero);
        await using var _ = scope;
        var filtro = new ReservaFiltro { Tamano = 100 };

        using var json = JsonDocument.Parse(await reservas.ListarJsonAsync(filtro, Ct));
        var total = json.RootElement.GetProperty("total").GetInt64();
        Assert.True(total > 0);
        Assert.Equal(Math.Min(total, 100), json.RootElement.GetProperty("items").GetArrayLength());
        var conteo = json.RootElement.GetProperty("conteo");
        Assert.True(conteo.GetProperty("ACTIVA").GetInt64() > 0);
        Assert.Equal(total, conteo.EnumerateObject().Sum(e => e.Value.GetInt64()));

        var bytes = await reservas.ExportarCsvAsync(filtro, Ct);
        var bom = Encoding.UTF8.GetPreamble();
        Assert.True(bytes.Take(bom.Length).SequenceEqual(bom));
        var lineas = Encoding.UTF8.GetString(bytes, bom.Length, bytes.Length - bom.Length)
            .Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.StartsWith("Reserva;Pedido;Cliente;SKU", lineas[0]);
        Assert.Equal(total, lineas.Length - 1);

        // Filtro por estado: el total coincide con el contador de ese estado.
        using var activas = JsonDocument.Parse(await reservas.ListarJsonAsync(new ReservaFiltro { Estado = "ACTIVA" }, Ct));
        Assert.Equal(conteo.GetProperty("ACTIVA").GetInt64(), activas.RootElement.GetProperty("total").GetInt64());
    }

    [SkippableFact]
    public async Task Estado_desconocido_o_rango_invertido_se_rechaza()
    {
        RequiereBase();
        var (scope, reservas) = await ServicioComoAsync<IReservaService>(Bodeguero);
        await using var _ = scope;
        var hoy = DateTimeOffset.UtcNow;

        await Assert.ThrowsAsync<ValidacionException>(() => reservas.ListarJsonAsync(new ReservaFiltro { Estado = "OTRO" }, Ct));
        await Assert.ThrowsAsync<ValidacionException>(() =>
            reservas.ExportarCsvAsync(new ReservaFiltro { Desde = hoy, Hasta = hoy.AddDays(-1) }, Ct));
    }

    private async Task CrearReservaAsync()
    {
        var (scope, pedidos) = await ServicioComoAsync<IPedidoService>(Vendedora);
        await using var _ = scope;
        var borrador = await PedidoDemoAsync("DEMO-04");
        await pedidos.ConfirmarReservaAsync(borrador, Ct);
    }
}
