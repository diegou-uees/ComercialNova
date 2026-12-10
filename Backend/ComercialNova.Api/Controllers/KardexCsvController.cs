using ComercialNova.Api.Configuration;
using ComercialNova.Application.DTOs.Inventario;
using ComercialNova.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ComercialNova.Api.Controllers;

/// <summary>Exportación del Kardex a CSV. La lógica está en <see cref="IMovimientoManualService"/>.</summary>
[ApiController, Authorize(Policy = Politicas.Bodega), Route("api/inventario/movimientos/csv")]
public sealed class KardexCsvController(IMovimientoManualService movimientos) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Exportar([FromQuery] MovimientoFiltro filtro, CancellationToken ct) =>
        File(await movimientos.ExportarKardexCsvAsync(filtro, ct), "text/csv; charset=utf-8", "kardex.csv");
}
