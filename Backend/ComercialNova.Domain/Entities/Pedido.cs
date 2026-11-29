using ComercialNova.Domain.Enums;

namespace ComercialNova.Domain.Entities;

/// <summary>
/// Tabla <c>nova.pedido</c>. <see cref="Total"/> es columna generada (<c>subtotal + impuesto</c>) y es solo de lectura.
/// Los metodos <c>Permite*</c> replican las precondiciones de las funciones PostgreSQL para dar
/// mensajes claros antes de invocarlas; la validacion definitiva la hace la funcion bajo bloqueo.
/// </summary>
public sealed class Pedido
{
    public long PedidoId { get; set; }
    public long ClienteId { get; set; }
    public long UsuarioId { get; set; }
    public long BodegaId { get; set; }
    public DateTime Fecha { get; set; }
    public string Estado { get; set; } = string.Empty;
    public decimal Subtotal { get; set; }
    public decimal Impuesto { get; set; }
    public decimal Total { get; set; }
    public string? Observaciones { get; set; }

    public EstadoPedido EstadoActual => CodigosBaseDatos.EstadoPedidoDesde(Estado);

    /// <summary>Precondicion de <c>nova.confirmar_reserva</c>.</summary>
    public bool PermiteReservar() => EstadoActual is EstadoPedido.Borrador or EstadoPedido.ReservaVencida;

    /// <summary>Precondicion de estado de <c>nova.confirmar_pago</c> (la vigencia de la reserva la valida la funcion).</summary>
    public bool PermitePagar() => EstadoActual == EstadoPedido.Reservado;

    /// <summary>Precondicion de <c>nova.entregar_pedido</c>.</summary>
    public bool PermiteEntregar() => EstadoActual == EstadoPedido.Facturado;

    /// <summary>Precondicion de <c>nova.cancelar_pedido_no_pagado</c>.</summary>
    public bool PermiteCancelar() =>
        EstadoActual is EstadoPedido.Borrador or EstadoPedido.Reservado or EstadoPedido.ReservaVencida;
}
