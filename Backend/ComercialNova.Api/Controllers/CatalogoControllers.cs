using ComercialNova.Application.DTOs.Catalogo;
using ComercialNova.Application.DTOs.Comunes;
using ComercialNova.Api.Configuration;
using ComercialNova.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ComercialNova.Api.Controllers;

/// <summary>Catalogo de productos.</summary>
[ApiController]
[Route("api/productos")]
[Produces("application/json")]
public sealed class ProductosController : ControllerBase
{
    private readonly ICatalogoService _catalogo;

    public ProductosController(ICatalogoService catalogo) => _catalogo = catalogo;

    /// <summary>Lista productos con filtros y paginacion.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ResultadoPaginado<ProductoDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public Task<ResultadoPaginado<ProductoDto>> Listar([FromQuery] ProductoFiltro filtro, CancellationToken ct) =>
        _catalogo.ListarProductosAsync(filtro, ct);

    /// <summary>Consulta un producto por <c>producto_id</c>.</summary>
    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(ProductoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public Task<ProductoDto> Obtener(long id, CancellationToken ct) => _catalogo.ObtenerProductoAsync(id, ct);

    /// <summary>
    /// Edita nombre, descripcion, precio y estado. El cuerpo lleva la <c>version</c> leida: si otro usuario
    /// guardo antes, responde 409 <c>VERSION_DESACTUALIZADA</c> sin modificar nada.
    /// </summary>
    [HttpPut("{id:long}")]
    [Authorize(Policy = Politicas.Catalogo)]
    [ProducesResponseType(typeof(ProductoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public Task<ProductoDto> Actualizar(long id, ActualizarProductoRequest solicitud, CancellationToken ct) =>
        _catalogo.ActualizarProductoAsync(id, solicitud, ct);
}

/// <summary>Clientes.</summary>
[ApiController]
[Route("api/clientes")]
[Produces("application/json")]
public sealed class ClientesController : ControllerBase
{
    private readonly ICatalogoService _catalogo;

    public ClientesController(ICatalogoService catalogo) => _catalogo = catalogo;

    /// <summary>Lista clientes con filtros y paginacion.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ResultadoPaginado<ClienteDto>), StatusCodes.Status200OK)]
    public Task<ResultadoPaginado<ClienteDto>> Listar([FromQuery] ClienteFiltro filtro, CancellationToken ct) =>
        _catalogo.ListarClientesAsync(filtro, ct);

    /// <summary>Consulta un cliente por <c>cliente_id</c>.</summary>
    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(ClienteDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public Task<ClienteDto> Obtener(long id, CancellationToken ct) => _catalogo.ObtenerClienteAsync(id, ct);
}

/// <summary>Bodegas.</summary>
[ApiController]
[Route("api/bodegas")]
[Produces("application/json")]
public sealed class BodegasController : ControllerBase
{
    private readonly ICatalogoService _catalogo;

    public BodegasController(ICatalogoService catalogo) => _catalogo = catalogo;

    /// <summary>Lista bodegas; <paramref name="activa"/> filtra por estado.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<BodegaDto>), StatusCodes.Status200OK)]
    public Task<IReadOnlyList<BodegaDto>> Listar([FromQuery] bool? activa, CancellationToken ct) =>
        _catalogo.ListarBodegasAsync(activa, ct);
}
