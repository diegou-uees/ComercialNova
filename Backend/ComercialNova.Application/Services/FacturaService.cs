using ComercialNova.Application.DTOs.Facturas;
using ComercialNova.Application.Exceptions;
using ComercialNova.Application.Interfaces;

namespace ComercialNova.Application.Services;

public sealed class FacturaService : IFacturaService
{
    private readonly IFacturaRepository _facturas;

    public FacturaService(IFacturaRepository facturas) => _facturas = facturas;

    public async Task<FacturaDto> ObtenerAsync(long facturaId, CancellationToken ct) =>
        await _facturas.ObtenerAsync(facturaId, ct) ?? throw new RecursoNoEncontradoException("Factura", facturaId);

    public async Task<FacturaDto> ObtenerPorPedidoAsync(long pedidoId, CancellationToken ct) =>
        await _facturas.ObtenerPorPedidoAsync(pedidoId, ct)
        ?? throw new RecursoNoEncontradoException("Factura del pedido", pedidoId);
}
