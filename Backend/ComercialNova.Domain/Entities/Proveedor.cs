namespace ComercialNova.Domain.Entities;

/// <summary>Tabla <c>nova.proveedor</c>.</summary>
public sealed class Proveedor
{
    public long ProveedorId { get; set; }
    public string? Identificacion { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Contacto { get; set; }
    public string? Correo { get; set; }
    public string? Telefono { get; set; }
    public bool Activo { get; set; }
}
