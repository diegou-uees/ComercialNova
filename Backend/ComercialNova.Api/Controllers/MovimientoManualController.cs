using System.ComponentModel.DataAnnotations;
using ComercialNova.Api.Configuration;
using ComercialNova.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ComercialNova.Api.Controllers;

/// <summary>Registro de movimientos manuales de inventario. La lógica está en <see cref="IMovimientoManualService"/>.</summary>
[ApiController, Authorize(Policy = Politicas.Bodega), Route("api/inventario/movimientos")]
public sealed class MovimientoManualController(IMovimientoManualService movimientos) : ControllerBase
{
    public sealed record Solicitud([Range(typeof(long), "1", "9223372036854775807")] long ProductoId, [Range(typeof(long), "1", "9223372036854775807")] long BodegaId, [Required, RegularExpression("^(ENTRADA|SALIDA|AJUSTE_POS|AJUSTE_NEG)$")] string Tipo, [Range(1, int.MaxValue)] int Cantidad, [MaxLength(120)] string? Referencia, [Required, MaxLength(1000)] string Motivo);

    [HttpPost]
    public async Task<IActionResult> Registrar(Solicitud d, CancellationToken ct)
    {
        var id = await movimientos.RegistrarAsync(new(d.ProductoId, d.BodegaId, d.Tipo, d.Cantidad, d.Referencia, d.Motivo), ct);
        return StatusCode(StatusCodes.Status201Created, new { movimientoId = id });
    }
}
