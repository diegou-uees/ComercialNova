namespace ComercialNova.Domain.Entities;

/// <summary>
/// Tabla <c>nova.usuario</c>. La columna <c>clave_hash</c> no se mapea a proposito:
/// la API nunca la lee ni la expone.
/// </summary>
public sealed class Usuario
{
    public long UsuarioId { get; set; }
    public long RolId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Correo { get; set; } = string.Empty;
    public bool Activo { get; set; }
    public DateTime CreadoEn { get; set; }
}
