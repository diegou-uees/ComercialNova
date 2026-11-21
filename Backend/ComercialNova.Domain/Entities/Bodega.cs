namespace ComercialNova.Domain.Entities;

/// <summary>Tabla <c>nova.bodega</c>. La columna es <c>activa</c>, no <c>activo</c>.</summary>
public sealed class Bodega
{
    public long BodegaId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Ubicacion { get; set; }
    public bool Activa { get; set; }
}
