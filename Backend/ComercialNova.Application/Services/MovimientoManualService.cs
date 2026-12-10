using ComercialNova.Application.DTOs.Inventario;
using ComercialNova.Application.Exceptions;
using ComercialNova.Application.Interfaces;
using ComercialNova.Application.Validators;

namespace ComercialNova.Application.Services;

/// <summary>
/// Movimientos manuales de inventario (entradas, salidas y ajustes) y exportación del Kardex. El saldo no se
/// edita directamente: cada cambio es un movimiento auditable que la base valida.
/// </summary>
public sealed class MovimientoManualService : IMovimientoManualService
{
    public const int MaximoExportacion = 10000;

    private readonly IMovimientoManualRepository _movimientos;
    private readonly IValidador<MovimientoFiltro> _validadorFiltro;
    private readonly IUsuarioActual _usuarioActual;

    public MovimientoManualService(IMovimientoManualRepository movimientos, IValidador<MovimientoFiltro> validadorFiltro,
        IUsuarioActual usuarioActual)
    {
        _movimientos = movimientos;
        _validadorFiltro = validadorFiltro;
        _usuarioActual = usuarioActual;
    }

    public Task<long> RegistrarAsync(MovimientoManual movimiento, CancellationToken ct) =>
        _movimientos.RegistrarAsync(movimiento, _usuarioActual.UsuarioIdRequerido(), ct);

    public async Task<byte[]> ExportarKardexCsvAsync(MovimientoFiltro filtro, CancellationToken ct)
    {
        _validadorFiltro.ValidarOLanzar(filtro);
        var items = await _movimientos.ExportarAsync(filtro, ct);
        if (items.Count > MaximoExportacion)
        {
            const string mensaje = "La exportación admite hasta 10000 movimientos. Reduzca el rango de fechas.";
            throw new ValidacionException(new Dictionary<string, string[]> { ["filtro"] = new[] { mensaje } }, mensaje);
        }
        return CsvSeguro.Armar("Id;Fecha UTC;SKU;Producto;Bodega;Tipo;Cantidad;Pedido;Usuario;Referencia;Motivo", items,
            m => new object?[] { m.MovimientoId, m.Fecha.ToString("O"), m.Sku, m.Producto, m.Bodega, m.Tipo, m.Cantidad,
                m.PedidoId, m.Usuario, m.Referencia, m.Observaciones });
    }
}
