namespace ComercialNova.Domain.Entities;

/// <summary>
/// Tabla <c>nova.existencia</c>, clave compuesta (<c>producto_id</c>, <c>bodega_id</c>).
/// Solo la modifican las funciones PostgreSQL; la API no escribe esta tabla.
/// </summary>
public sealed class Existencia
{
    public long ProductoId { get; set; }
    public long BodegaId { get; set; }
    public int CantidadFisica { get; set; }
    public int CantidadReservada { get; set; }
    public DateTime ActualizadoEn { get; set; }

    public int CantidadDisponible => CantidadFisica - CantidadReservada;
}
