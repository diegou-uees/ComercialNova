namespace ComercialNova.Domain.Entities;

/// <summary>Tabla <c>nova.cliente</c>.</summary>
public sealed class Cliente
{
    public long ClienteId { get; set; }
    public string TipoIdentificacion { get; set; } = string.Empty;
    public string Identificacion { get; set; } = string.Empty;
    public string NombreRazonSocial { get; set; } = string.Empty;
    public string? Direccion { get; set; }
    public string? Correo { get; set; }
    public string? Telefono { get; set; }
    public bool Activo { get; set; }
}
