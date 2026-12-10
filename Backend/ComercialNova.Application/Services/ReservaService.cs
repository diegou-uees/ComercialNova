using ComercialNova.Application.DTOs.Inventario;
using ComercialNova.Application.Exceptions;
using ComercialNova.Application.Interfaces;

namespace ComercialNova.Application.Services;

/// <summary>Consulta y exportación de reservas de inventario. No modifica reservas.</summary>
public sealed class ReservaService : IReservaService
{
    public const int MaximoExportacion = 10000;

    private readonly IReservaConsultaRepository _reservas;

    public ReservaService(IReservaConsultaRepository reservas) => _reservas = reservas;

    public Task<string> ListarJsonAsync(ReservaFiltro filtro, CancellationToken ct)
    {
        Validar(filtro);
        return _reservas.ListarJsonAsync(filtro, ct);
    }

    public async Task<byte[]> ExportarCsvAsync(ReservaFiltro filtro, CancellationToken ct)
    {
        Validar(filtro);
        // Se pide una fila de más para saber si el resultado supera el máximo sin contar aparte.
        var filas = await _reservas.ExportarAsync(filtro, MaximoExportacion + 1, ct);
        if (filas.Count > MaximoExportacion)
            throw Invalido("Reduzca los filtros a un máximo de 10000 reservas.");
        return CsvSeguro.Armar("Reserva;Pedido;Cliente;SKU;Producto;Cantidad;Bodega;Fecha UTC;Vence UTC;Estado;Estado pedido;Pagado", filas,
            r => new object?[] { r.ReservaId, r.PedidoId, r.Cliente, r.Sku, r.Producto, r.Cantidad, r.Bodega,
                r.FechaReserva.ToString("O"), r.FechaVencimiento.ToString("O"), r.Estado, r.EstadoPedido, r.Pagado });
    }

    private static void Validar(ReservaFiltro f)
    {
        var estadoValido = f.Estado is null || ReservaFiltro.EstadosValidos.Contains(f.Estado);
        var rangoValido = f.Desde is null || f.Hasta is null || f.Desde < f.Hasta;
        if (!estadoValido || !rangoValido)
            throw Invalido("Estado o rango de fechas inválido.");
    }

    private static ValidacionException Invalido(string mensaje) =>
        new(new Dictionary<string, string[]> { ["filtro"] = new[] { mensaje } }, mensaje);
}
