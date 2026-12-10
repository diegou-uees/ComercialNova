using System.ComponentModel.DataAnnotations;

namespace ComercialNova.Application.DTOs.Inventario;

/// <summary>Filtro de la consulta de reservas (pantalla de reservas y exportación CSV).</summary>
public sealed class ReservaFiltro
{
    public static readonly string[] EstadosValidos = { "ACTIVA", "CONSUMIDA", "LIBERADA", "VENCIDA" };

    [StringLength(200)] public string? Busqueda { get; set; }
    [Range(typeof(long), "1", "9223372036854775807")] public long? BodegaId { get; set; }
    public DateTimeOffset? Desde { get; set; }
    public DateTimeOffset? Hasta { get; set; }
    public string? Estado { get; set; }
    [Range(1, 10000000)] public int Pagina { get; set; } = 1;
    [Range(1, 100)] public int Tamano { get; set; } = 20;
}

/// <summary>Una reserva con los datos de su pedido, cliente, producto y bodega.</summary>
public sealed class ReservaFila
{
    public long ReservaId { get; set; }
    public long PedidoId { get; set; }
    public string Cliente { get; set; } = "";
    public string Sku { get; set; } = "";
    public string Producto { get; set; } = "";
    public int Cantidad { get; set; }
    public string Bodega { get; set; } = "";
    public DateTime FechaReserva { get; set; }
    public DateTime FechaVencimiento { get; set; }
    public string Estado { get; set; } = "";
    public string EstadoPedido { get; set; } = "";
    public bool Pagado { get; set; }
}
