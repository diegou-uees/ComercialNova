using ComercialNova.Application.DTOs.Inventario;
using ComercialNova.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ComercialNova.Api.Controllers;

/// <summary>Consulta y exportación de reservas. La lógica está en <see cref="IReservaService"/>.</summary>
[ApiController, Authorize, Route("api/inventario/reservas")]
public sealed class ReservasController(IReservaService reservas) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar([FromQuery] ReservaFiltro filtro, CancellationToken ct) =>
        Content(await reservas.ListarJsonAsync(filtro, ct), "application/json");

    [HttpGet("csv")]
    public async Task<IActionResult> Exportar([FromQuery] ReservaFiltro filtro, CancellationToken ct) =>
        File(await reservas.ExportarCsvAsync(filtro, ct), "text/csv; charset=utf-8", "reservas.csv");
}
