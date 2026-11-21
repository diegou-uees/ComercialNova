namespace ComercialNova.Application.DTOs.Seguridad;

/// <summary>Usuario activo resuelto desde <c>nova.usuario</c> y su rol.</summary>
public sealed class UsuarioAutenticado
{
    public long UsuarioId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Correo { get; set; } = string.Empty;
    public string Rol { get; set; } = string.Empty;
}
