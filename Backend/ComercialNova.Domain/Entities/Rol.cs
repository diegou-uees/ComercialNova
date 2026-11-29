namespace ComercialNova.Domain.Entities;

/// <summary>Tabla <c>nova.rol</c>.</summary>
public sealed class Rol
{
    public long RolId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
}
