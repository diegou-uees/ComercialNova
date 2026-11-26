using System.ComponentModel.DataAnnotations;
using ComercialNova.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
namespace ComercialNova.Api.Controllers;
[ApiController, Authorize(Policy="Administracion")]
public sealed class AdministracionController(IAdministracionRepository repo,IUsuarioActual actual,IPasswordHasher<CredencialUsuario> hasher):ControllerBase
{
 public sealed record UsuarioDto([Required,RegularExpression("^[a-zA-Z0-9._-]{1,50}$")] string NombreUsuario,[Required,MaxLength(150)] string Nombre,[Required,EmailAddress,MaxLength(200)] string Correo,[Range(typeof(long),"1","9223372036854775807")] long RolId,[MinLength(8),MaxLength(200)] string? Clave);
 public sealed record EstadoDto(bool Activo);
 public sealed record ClaveDto([Required,MinLength(8),MaxLength(200)] string Clave);
 public sealed record ParametroDto([Required,MaxLength(200)] string Valor);
 long Actor=>actual.UsuarioId!.Value;
 string Hash(string clave)=>hasher.HashPassword(new CredencialUsuario(),clave);
 [HttpGet("api/usuarios")] public async Task<IActionResult> Usuarios(CancellationToken ct)=>Ok(await repo.Usuarios(ct));
 [HttpGet("api/usuarios/{id:long}")] public async Task<IActionResult> Usuario(long id,CancellationToken ct){var u=(await repo.Usuarios(ct)).FirstOrDefault(x=>x.UsuarioId==id);return u is null?NotFound():Ok(u);}
 [HttpGet("api/roles")] public async Task<IActionResult> Roles(CancellationToken ct)=>Ok(await repo.Roles(ct));
 [HttpPost("api/usuarios")] public async Task<IActionResult> Crear(UsuarioDto d,CancellationToken ct){if(string.IsNullOrWhiteSpace(d.Clave))return BadRequest(new{detail="Ingrese una contraseña inicial."});var id=await repo.Guardar(Actor,null,d.NombreUsuario.ToLowerInvariant(),d.Nombre.Trim(),d.Correo.Trim().ToLowerInvariant(),d.RolId,Hash(d.Clave),ct);return Created($"/api/usuarios/{id}",new{usuarioId=id});}
 [HttpPut("api/usuarios/{id:long}")] public async Task<IActionResult> Editar(long id,UsuarioDto d,CancellationToken ct){await repo.Guardar(Actor,id,d.NombreUsuario.ToLowerInvariant(),d.Nombre.Trim(),d.Correo.Trim().ToLowerInvariant(),d.RolId,null,ct);return NoContent();}
 [HttpPatch("api/usuarios/{id:long}/estado")] public async Task<IActionResult> Estado(long id,EstadoDto d,CancellationToken ct){await repo.Estado(Actor,id,d.Activo,ct);return NoContent();}
 [HttpPut("api/usuarios/{id:long}/clave")] public async Task<IActionResult> Clave(long id,ClaveDto d,CancellationToken ct){await repo.Clave(Actor,id,Hash(d.Clave),ct);return NoContent();}
 [HttpPut("api/parametros/{clave}")] public async Task<IActionResult> Parametro(string clave,ParametroDto d,CancellationToken ct){var valor=d.Valor.Trim(); var limites=clave switch {"RESERVA_MINUTOS"=>(1,1440),"STOCK_BAJO_UMBRAL"=>(0,10000),"ALERTA_VENCIMIENTO_MINUTOS"=>(1,1440),"DASHBOARD_MAX_PAGINAS"=>(1,20),"RESERVAS_MAX_PEDIDOS"=>(1,200),_=>(-1,-1)}; if(clave=="ZONA_HORARIA"){if(valor!="America/Guayaquil"&&valor!="Pacific/Galapagos"&&valor!="UTC")return BadRequest(new{detail="Zona horaria no admitida."});}else{if(limites.Item1<0||!int.TryParse(valor,out var n)||n<limites.Item1||n>limites.Item2)return BadRequest(new{detail="Parámetro o valor fuera del rango permitido."});valor=n.ToString(System.Globalization.CultureInfo.InvariantCulture);}await repo.Parametro(Actor,clave,valor,ct);return NoContent();}
}
[ApiController,Authorize,Route("api/parametros")]
public sealed class ParametrosController(IAdministracionRepository repo):ControllerBase
{
 [HttpGet] public async Task<IActionResult> Listar(CancellationToken ct)=>Ok(await repo.Parametros(ct));
 [HttpGet("{clave}")] public async Task<IActionResult> Obtener(string clave,CancellationToken ct){var p=(await repo.Parametros(ct)).FirstOrDefault(x=>x.Clave==clave);return p is null?NotFound():Ok(p);}
}
