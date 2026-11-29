namespace ComercialNova.Domain.Enums;

/// <summary>Estados de <c>nova.pedido.estado</c> (CHECK de la tabla).</summary>
public enum EstadoPedido
{
    Borrador,
    Reservado,
    ReservaVencida,
    Pagado,
    Facturado,
    Entregado,
    Cancelado
}
