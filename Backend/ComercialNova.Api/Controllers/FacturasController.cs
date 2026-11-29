using ComercialNova.Application.DTOs.Facturas;
using ComercialNova.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ComercialNova.Api.Controllers;

/// <summary>Facturas internas de demostracion (no comprobantes electronicos SRI).</summary>
[ApiController]
[Route("api/facturas")]
[Produces("application/json")]
public sealed class FacturasController : ControllerBase
{
    private readonly IFacturaService _facturas;

    public FacturasController(IFacturaService facturas) => _facturas = facturas;

    /// <summary>Consulta una factura por <c>factura_id</c>.</summary>
    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(FacturaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public Task<FacturaDto> Obtener(long id, CancellationToken ct) => _facturas.ObtenerAsync(id, ct);

    /// <summary>Consulta la factura asociada a un pedido.</summary>
    [HttpGet("pedido/{pedidoId:long}")]
    [ProducesResponseType(typeof(FacturaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public Task<FacturaDto> ObtenerPorPedido(long pedidoId, CancellationToken ct) => _facturas.ObtenerPorPedidoAsync(pedidoId, ct);
}
