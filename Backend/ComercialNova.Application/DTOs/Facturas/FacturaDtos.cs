namespace ComercialNova.Application.DTOs.Facturas;

/// <summary>Factura interna de demostracion.</summary>
public sealed class FacturaDto
{
    public const string AvisoLegal =
        "Documento interno de demostracion. No es un comprobante electronico autorizado por el SRI.";

    public long FacturaId { get; set; }
    public long PedidoId { get; set; }
    public long ClienteId { get; set; }
    public string Cliente { get; set; } = string.Empty;
    public string Identificacion { get; set; } = string.Empty;
    public string Numero { get; set; } = string.Empty;
    public DateTime Fecha { get; set; }
    public decimal Subtotal { get; set; }
    public decimal Impuesto { get; set; }
    public decimal Total { get; set; }
    public string Estado { get; set; } = string.Empty;
    public string Aviso => AvisoLegal;
    public IReadOnlyList<DetalleFacturaDto> Detalles { get; set; } = Array.Empty<DetalleFacturaDto>();
}

public sealed class DetalleFacturaDto
{
    public long DetalleFacturaId { get; set; }
    public long ProductoId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string DescripcionSnapshot { get; set; } = string.Empty;
    public int Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }
    public decimal Subtotal { get; set; }
}
