using System.ComponentModel.DataAnnotations;
using ComercialNova.Application.Interfaces;
using ComercialNova.Api.Configuration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace ComercialNova.Api.Controllers;
[ApiController, Authorize(Policy=Politicas.Bodega), Route("api/inventario/movimientos")]
public sealed class MovimientoManualController(IMovimientoManualRepository repo,IUsuarioActual actual):ControllerBase
{
 public sealed record Solicitud([Range(typeof(long),"1","9223372036854775807")] long ProductoId,[Range(typeof(long),"1","9223372036854775807")] long BodegaId,[Required,RegularExpression("^(ENTRADA|SALIDA|AJUSTE_POS|AJUSTE_NEG)$")] string Tipo,[Range(1,int.MaxValue)] int Cantidad,[MaxLength(120)] string? Referencia,[Required,MaxLength(1000)] string Motivo);
 [HttpPost] public async Task<IActionResult> Registrar(Solicitud d,CancellationToken ct)
 {
  var id=await repo.RegistrarAsync(new(d.ProductoId,d.BodegaId,d.Tipo,d.Cantidad,d.Referencia,d.Motivo),actual.UsuarioId!.Value,ct);
  return StatusCode(201,new { movimientoId=id });
 }
}
