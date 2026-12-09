using ComercialNova.Application.DTOs.Comunes;

namespace ComercialNova.Application.DTOs.Catalogo;

/// <summary>Producto con nombres de categoria y proveedor.</summary>
public sealed class ProductoDto
{
    public long ProductoId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public decimal Precio { get; set; }
    public bool Activo { get; set; }
    public int Version { get; set; }
    public long? CategoriaId { get; set; }
    public string? Categoria { get; set; }
    public long? ProveedorId { get; set; }
    public string? Proveedor { get; set; }
    public DateTime CreadoEn { get; set; }
}

/// <summary>
/// Cuerpo de <c>PUT /api/productos/{id}</c>. <see cref="Version"/> es la que el usuario leyo: si otro empleado
/// guardo antes, la API responde 409 <c>VERSION_DESACTUALIZADA</c> y no pisa sus cambios (control optimista).
/// </summary>
public sealed class ActualizarProductoRequest
{
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public decimal Precio { get; set; }
    public bool Activo { get; set; }
    public int Version { get; set; }
}

/// <summary>Filtros de <c>GET /api/productos</c>.</summary>
public sealed class ProductoFiltro : PaginacionQuery
{
    /// <summary>Busca en nombre o SKU (contiene, sin distinguir mayusculas).</summary>
    public string? Texto { get; set; }
    public long? CategoriaId { get; set; }
    public bool? Activo { get; set; }
}

public sealed class ClienteDto
{
    public long ClienteId { get; set; }
    public string TipoIdentificacion { get; set; } = string.Empty;
    public string Identificacion { get; set; } = string.Empty;
    public string NombreRazonSocial { get; set; } = string.Empty;
    public string? Direccion { get; set; }
    public string? Correo { get; set; }
    public string? Telefono { get; set; }
    public bool Activo { get; set; }
}

/// <summary>Filtros de <c>GET /api/clientes</c>.</summary>
public sealed class ClienteFiltro : PaginacionQuery
{
    /// <summary>Busca en identificacion o nombre/razon social.</summary>
    public string? Texto { get; set; }
    public bool? Activo { get; set; }
}

public sealed class BodegaDto
{
    public long BodegaId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Ubicacion { get; set; }
    public bool Activa { get; set; }
}
