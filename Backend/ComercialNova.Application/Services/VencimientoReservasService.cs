using ComercialNova.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace ComercialNova.Application.Services;

/// <summary>
/// Vence reservas expiradas usando <c>nova.vencer_reservas</c>. Es seguro con varias instancias de la API:
/// la funcion toma los pedidos con <c>FOR UPDATE SKIP LOCKED</c>, de modo que cada instancia procesa
/// pedidos distintos y ninguna espera a otra.
/// </summary>
public sealed class VencimientoReservasService : IVencimientoReservasService
{
    private readonly IOperacionesPedidoRepository _operaciones;
    private readonly ILogger<VencimientoReservasService> _logger;

    public VencimientoReservasService(IOperacionesPedidoRepository operaciones, ILogger<VencimientoReservasService> logger)
    {
        _operaciones = operaciones;
        _logger = logger;
    }

    public async Task<int> VencerPendientesAsync(int limite, int maximoLotes, CancellationToken ct)
    {
        if (limite <= 0) throw new ArgumentOutOfRangeException(nameof(limite));
        if (maximoLotes <= 0) throw new ArgumentOutOfRangeException(nameof(maximoLotes));

        var total = 0;
        for (var lote = 1; lote <= maximoLotes; lote++)
        {
            ct.ThrowIfCancellationRequested();
            var vencidos = await _operaciones.VencerReservasAsync(limite, ct);
            total += vencidos;

            if (vencidos < limite)
            {
                break;
            }

            _logger.LogDebug("Lote {Lote} de vencimiento completo ({Vencidos}); se procesa el siguiente", lote, vencidos);
        }

        if (total > 0)
        {
            _logger.LogInformation("Se vencieron las reservas de {Total} pedidos", total);
        }

        return total;
    }
}
