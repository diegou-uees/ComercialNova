using ComercialNova.Application.DTOs.Catalogo;
using ComercialNova.Application.DTOs.Comunes;
using ComercialNova.Application.DTOs.Facturas;
using ComercialNova.Application.DTOs.Inventario;
using ComercialNova.Application.DTOs.Pedidos;

namespace ComercialNova.Application.Interfaces;

public interface ICatalogoService
{
    Task<ResultadoPaginado<ProductoDto>> ListarProductosAsync(ProductoFiltro filtro, CancellationToken ct);
    Task<ProductoDto> ObtenerProductoAsync(long productoId, CancellationToken ct);
    Task<ProductoDto> ActualizarProductoAsync(long productoId, ActualizarProductoRequest solicitud, CancellationToken ct);
    Task<ResultadoPaginado<ClienteDto>> ListarClientesAsync(ClienteFiltro filtro, CancellationToken ct);
    Task<ClienteDto> ObtenerClienteAsync(long clienteId, CancellationToken ct);
    Task<IReadOnlyList<BodegaDto>> ListarBodegasAsync(bool? activa, CancellationToken ct);
}

public interface IInventarioService
{
    Task<ResultadoPaginado<StockDto>> ConsultarStockAsync(StockFiltro filtro, CancellationToken ct);
    Task<ResultadoPaginado<MovimientoInventarioDto>> ConsultarKardexAsync(MovimientoFiltro filtro, CancellationToken ct);
}

public interface IPedidoService
{
    Task<PedidoDto> CrearAsync(CrearPedidoRequest solicitud, CancellationToken ct);
    Task<ResultadoPaginado<PedidoResumenDto>> ListarAsync(PedidoFiltro filtro, CancellationToken ct);
    Task<PedidoDto> ObtenerAsync(long pedidoId, CancellationToken ct);
    Task<PedidoDto> ConfirmarReservaAsync(long pedidoId, CancellationToken ct);
    Task<FacturaDto> ConfirmarPagoAsync(long pedidoId, PagarPedidoRequest solicitud, CancellationToken ct);
    Task<PedidoDto> EntregarAsync(long pedidoId, CancellationToken ct);
    Task<PedidoDto> CancelarAsync(long pedidoId, CancellationToken ct);
}

public interface IFacturaService
{
    Task<FacturaDto> ObtenerAsync(long facturaId, CancellationToken ct);
    Task<FacturaDto> ObtenerPorPedidoAsync(long pedidoId, CancellationToken ct);
}

public interface IVencimientoReservasService
{
    /// <summary>
    /// Ejecuta <c>nova.vencer_reservas</c> en lotes hasta que un lote devuelva menos que <paramref name="limite"/>
    /// o se alcance <paramref name="maximoLotes"/>.
    /// </summary>
    Task<int> VencerPendientesAsync(int limite, int maximoLotes, CancellationToken ct);
}
