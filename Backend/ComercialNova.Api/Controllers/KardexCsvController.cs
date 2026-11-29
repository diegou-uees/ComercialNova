using ComercialNova.Application.Validators;
using System.Text;
using ComercialNova.Api.Configuration;
using ComercialNova.Application.DTOs.Inventario;
using ComercialNova.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace ComercialNova.Api.Controllers;
[ApiController,Authorize(Policy=Politicas.Bodega),Route("api/inventario/movimientos/csv")]
public sealed class KardexCsvController(IMovimientoManualRepository repo, ComercialNova.Application.Validators.IValidador<MovimientoFiltro> validador):ControllerBase
{
 [HttpGet] public async Task<IActionResult> Exportar([FromQuery] MovimientoFiltro filtro,CancellationToken ct)
 {
  validador.ValidarOLanzar(filtro);
  var items=await repo.ExportarAsync(filtro,ct);
  if(items.Count>10000)return BadRequest(new {detail="La exportación admite hasta 10000 movimientos. Reduzca el rango de fechas."});
  var csv=new StringBuilder("Id;Fecha UTC;SKU;Producto;Bodega;Tipo;Cantidad;Pedido;Usuario;Referencia;Motivo\r\n");
   foreach(var m in items)csv.AppendLine(string.Join(";",new[]{Celda(m.MovimientoId),Celda(m.Fecha.ToString("O")),Celda(m.Sku),Celda(m.Producto),Celda(m.Bodega),Celda(m.Tipo),Celda(m.Cantidad),Celda(m.PedidoId),Celda(m.Usuario),Celda(m.Referencia),Celda(m.Observaciones)}));
  return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray(),"text/csv; charset=utf-8","kardex.csv");
 }
 private static string Celda(object? valor){var s=Convert.ToString(valor,System.Globalization.CultureInfo.InvariantCulture)??"";if(s.TrimStart().StartsWith('=')||s.TrimStart().StartsWith('+')||s.TrimStart().StartsWith('-')||s.TrimStart().StartsWith('@')||s.StartsWith('\t')||s.StartsWith('\r')||s.StartsWith('\n'))s="'"+s;return "\""+s.Replace("\"","\"\"")+"\"";}
}
