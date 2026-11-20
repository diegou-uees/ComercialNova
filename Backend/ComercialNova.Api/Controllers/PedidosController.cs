using ComercialNova.Api.Configuration;
using ComercialNova.Application.DTOs.Comunes;
using ComercialNova.Application.DTOs.Facturas;
using ComercialNova.Application.DTOs.Pedidos;
using ComercialNova.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ComercialNova.Api.Controllers;

/// <summary>Ciclo de vida del pedido. Reserva, pago, entrega y cancelacion invocan funciones de PostgreSQL.</summary>
[ApiController]
[Route("api/pedidos")]
[Produces("application/json")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
public sealed class PedidosController : ControllerBase
{
    private readonly IPedidoService _pedidos;

    public PedidosController(IPedidoService pedidos) => _pedidos = pedidos;

    /// <summary>Registra un pedido en BORRADOR. No reserva ni descuenta inventario.</summary>
    [HttpPost]
    [Authorize(Policy = Politicas.Ventas)]
    [ProducesResponseType(typeof(PedidoDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PedidoDto>> Crear([FromBody] CrearPedidoRequest solicitud, CancellationToken ct)
    {
        var pedido = await _pedidos.CrearAsync(solicitud, ct);
        return CreatedAtAction(nameof(Obtener), new { id = pedido.PedidoId }, pedido);
    }

    /// <summary>Lista pedidos con filtros (estado, cliente, bodega, fechas) y paginacion.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ResultadoPaginado<PedidoResumenDto>), StatusCodes.Status200OK)]
    public Task<ResultadoPaginado<PedidoResumenDto>> Listar([FromQuery] PedidoFiltro filtro, CancellationToken ct) =>
        _pedidos.ListarAsync(filtro, ct);

    /// <summary>Consulta un pedido con detalle, reservas, pago y factura.</summary>
    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(PedidoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public Task<PedidoDto> Obtener(long id, CancellationToken ct) => _pedidos.ObtenerAsync(id, ct);

    /// <summary>Confirma la reserva con nova.confirmar_reserva. 409 si no hay stock suficiente.</summary>
    [HttpPost("{id:long}/reservar")]
    [Authorize(Policy = Politicas.Ventas)]
    [ProducesResponseType(typeof(PedidoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public Task<PedidoDto> Reservar(long id, CancellationToken ct) => _pedidos.ConfirmarReservaAsync(id, ct);

    /// <summary>Confirma el pago simulado (nova.confirmar_pago) y devuelve la factura interna generada.</summary>
    [HttpPost("{id:long}/pagar")]
    [Authorize(Policy = Politicas.Cobros)]
    [ProducesResponseType(typeof(FacturaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public Task<FacturaDto> Pagar(long id, [FromBody] PagarPedidoRequest solicitud, CancellationToken ct) =>
        _pedidos.ConfirmarPagoAsync(id, solicitud, ct);

    /// <summary>Registra la entrega (nova.entregar_pedido): descuenta fisico, consume reservas y escribe el Kardex.</summary>
    [HttpPost("{id:long}/entregar")]
    [Authorize(Policy = Politicas.Bodega)]
    [ProducesResponseType(typeof(PedidoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public Task<PedidoDto> Entregar(long id, CancellationToken ct) => _pedidos.EntregarAsync(id, ct);

    /// <summary>Cancela un pedido no pagado (nova.cancelar_pedido_no_pagado) y libera sus reservas.</summary>
    [HttpPost("{id:long}/cancelar")]
    [Authorize(Policy = Politicas.Cancelacion)]
    [ProducesResponseType(typeof(PedidoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public Task<PedidoDto> Cancelar(long id, CancellationToken ct) => _pedidos.CancelarAsync(id, ct);
}
