using ComercialNova.Application.DTOs.Inventario;
namespace ComercialNova.Application.Interfaces;
public sealed record MovimientoManual(long ProductoId,long BodegaId,string Tipo,int Cantidad,string? Referencia,string Motivo);
public interface IMovimientoManualRepository
{
 Task<IReadOnlyList<MovimientoInventarioDto>> ExportarAsync(MovimientoFiltro filtro,CancellationToken ct);
 Task<long> RegistrarAsync(MovimientoManual movimiento,long actor,CancellationToken ct);
}
