using System.ComponentModel.DataAnnotations;
using ComercialNova.Application.DTOs.Seguridad;
using ComercialNova.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ComercialNova.Api.Controllers;

/// <summary>Usuarios, roles y parámetros (solo administrador). La lógica está en <see cref="IAdministracionService"/>.</summary>
[ApiController, Authorize(Policy = "Administracion")]
public sealed class AdministracionController(IAdministracionService administracion) : ControllerBase
{
    public sealed record UsuarioDto([Required, RegularExpression("^[a-zA-Z0-9._-]{1,50}$")] string NombreUsuario, [Required, MaxLength(150)] string Nombre, [Required, EmailAddress, MaxLength(200)] string Correo, [Range(typeof(long), "1", "9223372036854775807")] long RolId, [MinLength(8), MaxLength(200)] string? Clave);
    public sealed record EstadoDto(bool Activo);
    public sealed record ClaveDto([Required, MinLength(8), MaxLength(200)] string Clave);
    public sealed record ParametroDto([Required, MaxLength(200)] string Valor);

    private static GuardarUsuarioRequest Solicitud(UsuarioDto d) => new(d.NombreUsuario, d.Nombre, d.Correo, d.RolId, d.Clave);

    [HttpGet("api/usuarios")]
    public async Task<IActionResult> Usuarios(CancellationToken ct) => Ok(await administracion.ListarUsuariosAsync(ct));

    [HttpGet("api/usuarios/{id:long}")]
    public async Task<IActionResult> Usuario(long id, CancellationToken ct) => Ok(await administracion.ObtenerUsuarioAsync(id, ct));

    [HttpGet("api/roles")]
    public async Task<IActionResult> Roles(CancellationToken ct) => Ok(await administracion.ListarRolesAsync(ct));

    [HttpPost("api/usuarios")]
    public async Task<IActionResult> Crear(UsuarioDto d, CancellationToken ct)
    {
        var id = await administracion.CrearUsuarioAsync(Solicitud(d), ct);
        return Created($"/api/usuarios/{id}", new { usuarioId = id });
    }

    [HttpPut("api/usuarios/{id:long}")]
    public async Task<IActionResult> Editar(long id, UsuarioDto d, CancellationToken ct)
    {
        await administracion.EditarUsuarioAsync(id, Solicitud(d), ct);
        return NoContent();
    }

    [HttpPatch("api/usuarios/{id:long}/estado")]
    public async Task<IActionResult> Estado(long id, EstadoDto d, CancellationToken ct)
    {
        await administracion.CambiarEstadoAsync(id, d.Activo, ct);
        return NoContent();
    }

    [HttpPut("api/usuarios/{id:long}/clave")]
    public async Task<IActionResult> Clave(long id, ClaveDto d, CancellationToken ct)
    {
        await administracion.RestablecerClaveAsync(id, d.Clave, ct);
        return NoContent();
    }

    [HttpPut("api/parametros/{clave}")]
    public async Task<IActionResult> Parametro(string clave, ParametroDto d, CancellationToken ct)
    {
        await administracion.ActualizarParametroAsync(clave, d.Valor, ct);
        return NoContent();
    }
}

/// <summary>Lectura de parámetros para cualquier usuario autenticado.</summary>
[ApiController, Authorize, Route("api/parametros")]
public sealed class ParametrosController(IAdministracionService administracion) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken ct) => Ok(await administracion.ListarParametrosAsync(ct));

    [HttpGet("{clave}")]
    public async Task<IActionResult> Obtener(string clave, CancellationToken ct) => Ok(await administracion.ObtenerParametroAsync(clave, ct));
}
