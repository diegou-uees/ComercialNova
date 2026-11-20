using ComercialNova.Application.DTOs.Comunes;
using ComercialNova.Application.DTOs.Inventario;
using ComercialNova.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ComercialNova.Api.Controllers;

/// <summary>Consulta de existencias y Kardex (solo lectura).</summary>
[ApiController]
[Route("api/inventario")]
[Produces("application/json")]
public sealed class InventarioController : ControllerBase
{
    private readonly IInventarioService _inventario;

    public InventarioController(IInventarioService inventario) => _inventario = inventario;

    /// <summary>Consulta la vista nova.v_stock (fisico, reservado y disponible por bodega).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ResultadoPaginado<StockDto>), StatusCodes.Status200OK)]
    public Task<ResultadoPaginado<StockDto>> Stock([FromQuery] StockFiltro filtro, CancellationToken ct) =>
        _inventario.ConsultarStockAsync(filtro, ct);

    /// <summary>Consulta el Kardex (nova.movimiento_inventario), del mas reciente al mas antiguo.</summary>
    [HttpGet("movimientos")]
    [ProducesResponseType(typeof(ResultadoPaginado<MovimientoInventarioDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public Task<ResultadoPaginado<MovimientoInventarioDto>> Movimientos([FromQuery] MovimientoFiltro filtro, CancellationToken ct) =>
        _inventario.ConsultarKardexAsync(filtro, ct);
}
