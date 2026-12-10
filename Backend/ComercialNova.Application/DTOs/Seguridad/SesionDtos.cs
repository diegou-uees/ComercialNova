using ComercialNova.Application.Interfaces;

namespace ComercialNova.Application.DTOs.Seguridad;

/// <summary>Datos del usuario que se pueden mostrar en la interfaz (sin hash de contraseña).</summary>
public sealed record UsuarioPublico(long UsuarioId, string NombreUsuario, string Nombre, string Correo, string Rol)
{
    public static UsuarioPublico Desde(CredencialUsuario u) => new(u.UsuarioId, u.NombreUsuario, u.Nombre, u.Correo, u.Rol);
}

public sealed record SesionIniciada(string Token, DateTime ExpiraEn, UsuarioPublico Usuario);

/// <summary>Alta o edición de un usuario desde Administración. La clave solo se usa al crear.</summary>
public sealed record GuardarUsuarioRequest(string NombreUsuario, string Nombre, string Correo, long RolId, string? Clave);
