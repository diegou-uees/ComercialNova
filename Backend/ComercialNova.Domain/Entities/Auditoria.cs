namespace ComercialNova.Domain.Entities;

/// <summary>Tabla <c>nova.auditoria</c>. <see cref="Detalle"/> es <c>jsonb</c> serializado como texto.</summary>
public sealed class Auditoria
{
    public const string EntidadPedido = "PEDIDO";
    public const string EntidadProducto = "PRODUCTO";

    public long AuditoriaId { get; set; }
    public long? UsuarioId { get; set; }
    public string Entidad { get; set; } = string.Empty;
    public long RegistroId { get; set; }
    public string Accion { get; set; } = string.Empty;
    public DateTime Fecha { get; set; }
    public string? Detalle { get; set; }
}
