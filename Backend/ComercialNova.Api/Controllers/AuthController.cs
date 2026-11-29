using System.ComponentModel.DataAnnotations;
using ComercialNova.Api.Configuration;
using ComercialNova.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
namespace ComercialNova.Api.Controllers;
[ApiController, Route("api/auth")]
public sealed class AuthController(ICredencialesRepository repo, IPasswordHasher<CredencialUsuario> hasher, JwtNova jwt, IUsuarioActual actual) : ControllerBase
{
    public sealed record LoginDto([Required, MaxLength(200)] string Usuario, [Required, MaxLength(200)] string Clave);
    public sealed record CambioDto([Required, MaxLength(200)] string ClaveActual, [Required, MinLength(8), MaxLength(200)] string ClaveNueva);
    private static object Publico(CredencialUsuario u) => new { u.UsuarioId, u.NombreUsuario, u.Nombre, u.Correo, u.Rol };
    private bool Valida(CredencialUsuario u, string clave)
    {
        try { return hasher.VerifyHashedPassword(u, u.ClaveHash, clave) != PasswordVerificationResult.Failed; }
        catch (FormatException) { return false; }
    }
    [AllowAnonymous, HttpPost("login")]
    public async Task<IActionResult> Login(LoginDto dto, CancellationToken ct)
    {
        var u = await repo.BuscarAsync(dto.Usuario.Trim(), ct);
        if (u is null || !Valida(u,dto.Clave)) return Unauthorized(new { detail="Usuario o contraseña incorrectos." });
        var (token, expiraEn) = jwt.Emitir(u);
        return Ok(new { token, expiraEn, usuario=Publico(u) });
    }
    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        var u = await repo.ObtenerAsync(actual.UsuarioId!.Value,ct);
        return u is null ? Unauthorized() : Ok(Publico(u));
    }
    [HttpPost("cambiar-clave")]
    public async Task<IActionResult> Cambiar(CambioDto dto, CancellationToken ct)
    {
        var u = await repo.ObtenerAsync(actual.UsuarioId!.Value,ct);
        if (u is null) return Unauthorized();
        if (!Valida(u,dto.ClaveActual)) return BadRequest(new { detail="Contraseña actual incorrecta." });
        if (dto.ClaveActual == dto.ClaveNueva) return BadRequest(new { detail="La nueva contraseña debe ser diferente." });
        if (!await repo.CambiarAsync(u.UsuarioId,u.ClaveHash,hasher.HashPassword(u,dto.ClaveNueva),ct)) return Conflict(new { detail="La contraseña cambió. Intente nuevamente." });
        return NoContent();
    }
}
