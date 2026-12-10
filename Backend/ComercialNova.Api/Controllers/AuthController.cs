using System.ComponentModel.DataAnnotations;
using ComercialNova.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ComercialNova.Api.Controllers;

/// <summary>Inicio de sesión y cuenta propia. La lógica está en <see cref="IAuthService"/>.</summary>
[ApiController, Route("api/auth")]
public sealed class AuthController(IAuthService auth) : ControllerBase
{
    public sealed record LoginDto([Required, MaxLength(200)] string Usuario, [Required, MaxLength(200)] string Clave);
    public sealed record CambioDto([Required, MaxLength(200)] string ClaveActual, [Required, MinLength(8), MaxLength(200)] string ClaveNueva);

    [AllowAnonymous, HttpPost("login")]
    public async Task<IActionResult> Login(LoginDto dto, CancellationToken ct) =>
        Ok(await auth.IniciarSesionAsync(dto.Usuario, dto.Clave, ct));

    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken ct) => Ok(await auth.ObtenerActualAsync(ct));

    [HttpPost("cambiar-clave")]
    public async Task<IActionResult> Cambiar(CambioDto dto, CancellationToken ct)
    {
        await auth.CambiarClaveAsync(dto.ClaveActual, dto.ClaveNueva, ct);
        return NoContent();
    }
}
