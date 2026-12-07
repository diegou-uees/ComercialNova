using ComercialNova.Application.DTOs.Catalogo;
using ComercialNova.Application.DTOs.Comunes;
using ComercialNova.Application.DTOs.Facturas;
using ComercialNova.Application.DTOs.Inventario;
using ComercialNova.Application.DTOs.Pedidos;
using ComercialNova.Application.DTOs.Seguridad;
using ComercialNova.Domain.Entities;

namespace ComercialNova.Application.Interfaces;

// Contratos de persistencia. Los implementa ComercialNova.Infrastructure con Dapper + Npgsql.
// Las consultas devuelven DTO de lectura; los comandos de inventario delegan en funciones PostgreSQL.

public interface IProductoRepository
{
    Task<ResultadoPaginado<ProductoDto>> ListarAsync(ProductoFiltro filtro, CancellationToken ct);
    Task<ProductoDto?> ObtenerAsync(long productoId, CancellationToken ct);
    Task<IReadOnlyList<Producto>> ObtenerPorIdsAsync(IReadOnlyCollection<long> productoIds, CancellationToken ct);

    /// <summary>
    /// Actualiza el producto solo si su version sigue siendo <see cref="ActualizarProductoRequest.Version"/>
    /// y la incrementa. Lanza <c>VersionDesactualizadaException</c> si otro la cambio antes.
    /// </summary>
    Task ActualizarAsync(long productoId, ActualizarProductoRequest datos, long usuarioId, CancellationToken ct);
}

public interface IClienteRepository
{
    Task<ResultadoPaginado<ClienteDto>> ListarAsync(ClienteFiltro filtro, CancellationToken ct);
    Task<Cliente?> ObtenerAsync(long clienteId, CancellationToken ct);
}

public interface IBodegaRepository
{
    Task<IReadOnlyList<Bodega>> ListarAsync(bool? activa, CancellationToken ct);
    Task<Bodega?> ObtenerAsync(long bodegaId, CancellationToken ct);
}

public interface IInventarioRepository
{
    Task<ResultadoPaginado<StockDto>> ListarStockAsync(StockFiltro filtro, CancellationToken ct);
    Task<ResultadoPaginado<MovimientoInventarioDto>> ListarMovimientosAsync(MovimientoFiltro filtro, CancellationToken ct);
}

public interface IPedidoRepository
{
    /// <summary>Inserta cabecera, detalle (precios desde <c>nova.producto</c>), totales y auditoria en una transaccion.</summary>
    Task<long> CrearAsync(NuevoPedido pedido, CancellationToken ct);

    Task<Pedido?> ObtenerCabeceraAsync(long pedidoId, CancellationToken ct);
    Task<PedidoDto?> ObtenerAsync(long pedidoId, CancellationToken ct);
    Task<ResultadoPaginado<PedidoResumenDto>> ListarAsync(PedidoFiltro filtro, CancellationToken ct);
}

/// <summary>
/// Invoca las funciones transaccionales de <c>nova</c>. No existe una implementacion paralela en C#:
/// toda modificacion de existencias, reservas, pagos, facturas y Kardex ocurre dentro de PostgreSQL.
/// </summary>
public interface IOperacionesPedidoRepository
{
    Task ConfirmarReservaAsync(long pedidoId, long usuarioId, CancellationToken ct);

    /// <returns>El <c>factura_id</c> generado.</returns>
    Task<long> ConfirmarPagoAsync(long pedidoId, string metodo, string? referencia, long usuarioId, CancellationToken ct);

    Task EntregarAsync(long pedidoId, long usuarioId, CancellationToken ct);
    Task CancelarAsync(long pedidoId, long usuarioId, CancellationToken ct);

    /// <returns>Numero de pedidos cuyas reservas vencieron.</returns>
    Task<int> VencerReservasAsync(int limite, CancellationToken ct);
}

public interface IFacturaRepository
{
    Task<FacturaDto?> ObtenerAsync(long facturaId, CancellationToken ct);
    Task<FacturaDto?> ObtenerPorPedidoAsync(long pedidoId, CancellationToken ct);
}

public interface IUsuarioRepository
{
    /// <summary>Devuelve el usuario solo si existe y esta activo.</summary>
    Task<UsuarioAutenticado?> ObtenerActivoAsync(long usuarioId, CancellationToken ct);
}

public interface IEstadoBaseDatos
{
    Task<bool> PuedeConectarAsync(CancellationToken ct);
}
