using ComercialNova.Application.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace ComercialNova.Api.Configuration;

/// <summary>Hash de contraseñas con <see cref="PasswordHasher{TUser}"/> de ASP.NET Core Identity (PBKDF2).</summary>
public sealed class HashClavesIdentity(IPasswordHasher<CredencialUsuario> hasher) : IHashClaves
{
    public string Calcular(CredencialUsuario usuario, string clave) => hasher.HashPassword(usuario, clave);

    public bool Verificar(CredencialUsuario usuario, string clave)
    {
        try { return hasher.VerifyHashedPassword(usuario, usuario.ClaveHash, clave) != PasswordVerificationResult.Failed; }
        catch (FormatException) { return false; } // hash guardado con formato inválido: se trata como clave incorrecta
    }
}
