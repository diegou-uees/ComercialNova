using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using ComercialNova.Application.Interfaces;
namespace ComercialNova.Api.Configuration;
public sealed class JwtNova : IEmisorToken
{
    public const string Emisor = "comercialnova";
    public const string Audiencia = "comercialnova-api";
    public SymmetricSecurityKey Clave { get; }
    private readonly int minutos;
    public JwtNova(IConfiguration config)
    {
        var secreto = config["JwtNova:Clave"];
        if (string.IsNullOrWhiteSpace(secreto) || Encoding.UTF8.GetByteCount(secreto) < 32)
            throw new InvalidOperationException("Configure JwtNova:Clave con al menos 32 bytes mediante user-secrets.");
        Clave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secreto));
        minutos = config.GetValue("JwtNova:Minutos", 60);
        if (minutos < 1 || minutos > 1440) throw new InvalidOperationException("JwtNova:Minutos fuera de rango.");
    }
    public (string Token, DateTime ExpiraEn) Emitir(CredencialUsuario u)
    {
        var ahora = DateTime.UtcNow;
        var expira = ahora.AddMinutes(minutos);
        var jwt = new JwtSecurityToken(Emisor, Audiencia, new[] { new Claim("sub", u.UsuarioId.ToString()), new Claim("nombre",u.Nombre), new Claim("rol",u.Rol), new Claim("jti",Guid.NewGuid().ToString()) }, ahora, expira, new SigningCredentials(Clave, SecurityAlgorithms.HmacSha256));
        return (new JwtSecurityTokenHandler().WriteToken(jwt), expira);
    }
}
