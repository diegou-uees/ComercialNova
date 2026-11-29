namespace ComercialNova.Domain.Entities;

/// <summary>Tabla <c>nova.categoria</c>.</summary>
public sealed class Categoria
{
    public long CategoriaId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public bool Activo { get; set; }
}
