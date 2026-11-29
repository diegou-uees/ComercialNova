using ComercialNova.Application.DTOs.Comunes;
using ComercialNova.Application.DTOs.Inventario;
using ComercialNova.Application.Interfaces;
using ComercialNova.Application.Validators;

namespace ComercialNova.Application.Services;

/// <summary>Consultas de inventario. Este servicio no modifica existencias.</summary>
public sealed class InventarioService : IInventarioService
{
    private readonly IInventarioRepository _inventario;
    private readonly IValidador<MovimientoFiltro> _validadorMovimientos;

    public InventarioService(IInventarioRepository inventario, IValidador<MovimientoFiltro> validadorMovimientos)
    {
        _inventario = inventario;
        _validadorMovimientos = validadorMovimientos;
    }

    public Task<ResultadoPaginado<StockDto>> ConsultarStockAsync(StockFiltro filtro, CancellationToken ct)
    {
        ValidacionPaginacion.Validar(filtro).LanzarSiInvalido();
        return _inventario.ListarStockAsync(filtro, ct);
    }

    public Task<ResultadoPaginado<MovimientoInventarioDto>> ConsultarKardexAsync(MovimientoFiltro filtro, CancellationToken ct)
    {
        _validadorMovimientos.ValidarOLanzar(filtro);
        return _inventario.ListarMovimientosAsync(filtro, ct);
    }
}
