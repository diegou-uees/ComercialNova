using ComercialNova.Application.DTOs.Inventario;

namespace ComercialNova.Application.Interfaces;

/// <summary>Consultas de solo lectura sobre las reservas de inventario.</summary>
public interface IReservaConsultaRepository
{
    /// <summary>Página de reservas con contadores por estado, como JSON (filas y contadores en la misma instantánea).</summary>
    Task<string> ListarJsonAsync(ReservaFiltro filtro, CancellationToken ct);

    /// <summary>Reservas que cumplen el filtro, hasta <paramref name="limite"/> filas.</summary>
    Task<IReadOnlyList<ReservaFila>> ExportarAsync(ReservaFiltro filtro, int limite, CancellationToken ct);
}
