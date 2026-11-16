namespace ComercialNova.Domain.Entities;

/// <summary>Tabla <c>nova.producto</c>. <see cref="Version"/> soporta control optimista.</summary>
public sealed class Producto
{
    public long ProductoId { get; set; }
    public long? CategoriaId { get; set; }
    public long? ProveedorId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public decimal Precio { get; set; }
    public bool Activo { get; set; }
    public int Version { get; set; }
    public DateTime CreadoEn { get; set; }
}
