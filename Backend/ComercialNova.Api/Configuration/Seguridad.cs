using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using ComercialNova.Application.Interfaces;
using ComercialNova.Domain.Enums;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;

namespace ComercialNova.Api.Configuration;

/// <summary>Politicas de autorizacion por rol (roles leidos de nova.rol, no del token).</summary>
public static class Politicas
{
    public const string Ventas = "Ventas";
    public const string Cobros = "Cobros";
    public const string Bodega = "Bodega";
    public const string Cancelacion = "Cancelacion";
    public const string Catalogo = "Catalogo";
}

public static class ClaimsNova
{
    public const string UsuarioId = "nova:usuario_id";
    public const string Subject = "sub";
}

public static class SeguridadExtensions
{
    /// <summary>
    /// Autenticacion JWT Bearer. La API valida tokens pero NO los emite: no hay login porque los hashes
    /// de nova.usuario son marcadores. Los parametros de validacion se leen de
    /// <c>Authentication:Schemes:Bearer</c> (formato estandar de ASP.NET Core y de <c>dotnet user-jwts</c>).
    /// </summary>
    public static IServiceCollection AddSeguridadComercialNova(this IServiceCollection services, IConfiguration configuration)
    {
        var jwt = new JwtNova(configuration);
        services.AddSingleton(jwt);
        services.AddSingleton<IEmisorToken>(jwt);
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(opciones =>
            {
                // Se conservan los nombres originales de los claims (sub) y se ignoran roles del token.
                opciones.MapInboundClaims = false;
                opciones.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true, ValidIssuer = JwtNova.Emisor,
                    ValidateAudience = true, ValidAudience = JwtNova.Audiencia,
                    ValidateLifetime = true, RequireExpirationTime = true,
                    RequireSignedTokens = true, ValidateIssuerSigningKey = true,
                    IssuerSigningKey = jwt.Clave,
                    IssuerSigningKeyResolver = (_, _, _, _) => new[] { jwt.Clave },
                    ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
                    ClockSkew = TimeSpan.Zero
                };
                opciones.TokenValidationParameters.NameClaimType = ClaimsNova.Subject;
                opciones.TokenValidationParameters.RoleClaimType = "nova_rol_no_confiable";
            });

        services.AddScoped<IClaimsTransformation, UsuarioClaimsTransformation>();

        services.AddAuthorization(opciones =>
        {
            var usuarioValido = new AuthorizationPolicyBuilder(JwtBearerDefaults.AuthenticationScheme)
                .RequireAuthenticatedUser()
                .RequireClaim(ClaimsNova.UsuarioId)
                .Build();

            opciones.AddPolicy("Administracion", p => p.Combine(usuarioValido).RequireRole(RolesSistema.Administrador));
            opciones.DefaultPolicy = usuarioValido;
            opciones.FallbackPolicy = usuarioValido;

            opciones.AddPolicy(Politicas.Ventas, p => p.Combine(usuarioValido)
                .RequireRole(RolesSistema.Vendedor, RolesSistema.Administrador));
            opciones.AddPolicy(Politicas.Cobros, p => p.Combine(usuarioValido)
                .RequireRole(RolesSistema.Vendedor, RolesSistema.Administrador));
            opciones.AddPolicy(Politicas.Bodega, p => p.Combine(usuarioValido)
                .RequireRole(RolesSistema.Bodeguero, RolesSistema.Administrador));
            opciones.AddPolicy(Politicas.Catalogo, p => p.Combine(usuarioValido)
                .RequireRole(RolesSistema.Bodeguero, RolesSistema.Administrador));
            opciones.AddPolicy(Politicas.Cancelacion, p => p.Combine(usuarioValido)
                .RequireRole(RolesSistema.Vendedor, RolesSistema.Administrador));
        });

        services.AddHttpContextAccessor();
        services.AddScoped<IUsuarioActual, UsuarioActualHttp>();
        return services;
    }
}

/// <summary>
/// Resuelve el claim <c>sub</c> contra nova.usuario. Si el usuario no existe o esta inactivo, no se agrega
/// el claim nova:usuario_id y las politicas responden 403. El rol se toma de la base de datos.
/// </summary>
public sealed class UsuarioClaimsTransformation : IClaimsTransformation
{
    private readonly IUsuarioRepository _usuarios;
    private readonly ILogger<UsuarioClaimsTransformation> _logger;

    public UsuarioClaimsTransformation(IUsuarioRepository usuarios, ILogger<UsuarioClaimsTransformation> logger)
    {
        _usuarios = usuarios;
        _logger = logger;
    }

    public async Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        if (principal.Identity?.IsAuthenticated != true || principal.HasClaim(c => c.Type == ClaimsNova.UsuarioId))
        {
            return principal;
        }

        var sub = principal.FindFirst(ClaimsNova.Subject)?.Value;
        if (!long.TryParse(sub, out var usuarioId) || usuarioId <= 0)
        {
            _logger.LogWarning("Token con claim sub no numerico; no se asocia a un usuario de nova");
            return principal;
        }

        var usuario = await _usuarios.ObtenerActivoAsync(usuarioId, CancellationToken.None);
        if (usuario is null)
        {
            _logger.LogWarning("El usuario {UsuarioId} del token no existe o esta inactivo", usuarioId);
            return principal;
        }

        var identidad = new ClaimsIdentity("ComercialNova", ClaimTypes.Name, ClaimTypes.Role);
        identidad.AddClaim(new Claim(ClaimsNova.UsuarioId, usuario.UsuarioId.ToString()));
        identidad.AddClaim(new Claim(ClaimTypes.Name, usuario.Nombre));
        identidad.AddClaim(new Claim(ClaimTypes.Role, usuario.Rol));

        var resultado = principal.Clone();
        resultado.AddIdentity(identidad);
        return resultado;
    }
}

public sealed class UsuarioActualHttp : IUsuarioActual
{
    private readonly IHttpContextAccessor _accesor;

    public UsuarioActualHttp(IHttpContextAccessor accesor) => _accesor = accesor;

    public long? UsuarioId =>
        long.TryParse(_accesor.HttpContext?.User.FindFirst(ClaimsNova.UsuarioId)?.Value, out var id) ? id : null;

    public string? Rol => _accesor.HttpContext?.User.FindFirst(ClaimTypes.Role)?.Value;
}
