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

/// <summary>Inicio de sesión, usuario actual y cambio de la propia contraseña.</summary>
public interface IAuthService
{
    Task<DTOs.Seguridad.SesionIniciada> IniciarSesionAsync(string usuario, string clave, CancellationToken ct);
    Task<DTOs.Seguridad.UsuarioPublico> ObtenerActualAsync(CancellationToken ct);
    Task CambiarClaveAsync(string claveActual, string claveNueva, CancellationToken ct);
}

/// <summary>Usuarios, roles y parámetros operativos (Administración).</summary>
public interface IAdministracionService
{
    Task<IEnumerable<UsuarioAdmin>> ListarUsuariosAsync(CancellationToken ct);
    Task<UsuarioAdmin> ObtenerUsuarioAsync(long usuarioId, CancellationToken ct);
    Task<IEnumerable<RolAdmin>> ListarRolesAsync(CancellationToken ct);
    Task<long> CrearUsuarioAsync(DTOs.Seguridad.GuardarUsuarioRequest solicitud, CancellationToken ct);
    Task EditarUsuarioAsync(long usuarioId, DTOs.Seguridad.GuardarUsuarioRequest solicitud, CancellationToken ct);
    Task CambiarEstadoAsync(long usuarioId, bool activo, CancellationToken ct);
    Task RestablecerClaveAsync(long usuarioId, string clave, CancellationToken ct);
    Task<IEnumerable<ParametroAdmin>> ListarParametrosAsync(CancellationToken ct);
    Task<ParametroAdmin> ObtenerParametroAsync(string clave, CancellationToken ct);
    Task ActualizarParametroAsync(string clave, string valor, CancellationToken ct);
}

/// <summary>Movimientos manuales de inventario y exportación del Kardex.</summary>
public interface IMovimientoManualService
{
    Task<long> RegistrarAsync(MovimientoManual movimiento, CancellationToken ct);
    Task<byte[]> ExportarKardexCsvAsync(MovimientoFiltro filtro, CancellationToken ct);
}

/// <summary>Consulta y exportación de reservas de inventario.</summary>
public interface IReservaService
{
    Task<string> ListarJsonAsync(ReservaFiltro filtro, CancellationToken ct);
    Task<byte[]> ExportarCsvAsync(ReservaFiltro filtro, CancellationToken ct);
}
