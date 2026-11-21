using System.ComponentModel.DataAnnotations;
using ComercialNova.Domain.Enums;

namespace ComercialNova.Application.DTOs.Pedidos;

/// <summary>Solicitud para registrar un pedido en estado BORRADOR. Los precios se toman de la base de datos.</summary>
public sealed class CrearPedidoRequest
{
    [Range(1, long.MaxValue)]
    public long ClienteId { get; set; }

    [Range(1, long.MaxValue)]
    public long BodegaId { get; set; }

    [StringLength(1000)]
    public string? Observaciones { get; set; }

    [Required]
    public List<LineaPedidoRequest> Lineas { get; set; } = new();
}

/// <summary>Linea del pedido: producto y cantidad. No se acepta precio desde el cliente.</summary>
public sealed class LineaPedidoRequest
{
    [Range(1, long.MaxValue)]
    public long ProductoId { get; set; }

    /// <summary>Cantidad positiva. La validacion de aplicacion devuelve un mensaje especifico si es 0 o negativa.</summary>
    public int Cantidad { get; set; }
}

/// <summary>Confirmacion de pago simulado. El monto es siempre el total del pedido.</summary>
public sealed class PagarPedidoRequest
{
    /// <summary>EFECTIVO, TARJETA o TRANSFERENCIA.</summary>
    [Required]
    public MetodoPago? Metodo { get; set; }

    /// <summary>Referencia libre del pago simulado (maximo 120 caracteres).</summary>
    [StringLength(120)]
    public string? Referencia { get; set; }
}

/// <summary>Datos de escritura que la capa de aplicacion entrega al repositorio.</summary>
public sealed record NuevoPedido(
    long ClienteId,
    long BodegaId,
    long UsuarioId,
    string? Observaciones,
    IReadOnlyList<LineaNuevoPedido> Lineas);

public sealed record LineaNuevoPedido(long ProductoId, int Cantidad);
