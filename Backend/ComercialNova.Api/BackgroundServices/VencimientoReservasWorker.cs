using System.ComponentModel.DataAnnotations;
using ComercialNova.Application.Interfaces;
using Microsoft.Extensions.Options;

namespace ComercialNova.Api.BackgroundServices;

public sealed class VencimientoReservasOptions
{
    public const string Seccion = "VencimientoReservas";

    public bool Habilitado { get; set; } = true;

    [Range(5, 86_400)]
    public int IntervaloSegundos { get; set; } = 60;

    /// <summary>Valor de <c>p_limite</c> en cada llamada a nova.vencer_reservas.</summary>
    [Range(1, 10_000)]
    public int Limite { get; set; } = 100;

    [Range(1, 1_000)]
    public int MaximoLotesPorCiclo { get; set; } = 10;
}

/// <summary>
/// Ejecuta periodicamente nova.vencer_reservas. Es seguro con varias instancias de la API porque la funcion
/// selecciona pedidos con FOR UPDATE SKIP LOCKED: dos instancias simultaneas procesan pedidos distintos.
/// Un fallo en un ciclo se registra y el servicio continua en el siguiente.
/// </summary>
public sealed class VencimientoReservasWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly IOptionsMonitor<VencimientoReservasOptions> _opciones;
    private readonly ILogger<VencimientoReservasWorker> _logger;

    public VencimientoReservasWorker(IServiceScopeFactory scopes, IOptionsMonitor<VencimientoReservasOptions> opciones,
        ILogger<VencimientoReservasWorker> logger)
    {
        _scopes = scopes;
        _opciones = opciones;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken detener)
    {
        var opciones = _opciones.CurrentValue;
        if (!opciones.Habilitado)
        {
            _logger.LogInformation("Vencimiento automatico de reservas deshabilitado por configuracion");
            return;
        }

        _logger.LogInformation("Vencimiento de reservas cada {Intervalo}s (limite {Limite})", opciones.IntervaloSegundos, opciones.Limite);
        using var temporizador = new PeriodicTimer(TimeSpan.FromSeconds(opciones.IntervaloSegundos));

        try
        {
            do
            {
                await EjecutarCicloAsync(detener);
            }
            while (await temporizador.WaitForNextTickAsync(detener));
        }
        catch (OperationCanceledException) when (detener.IsCancellationRequested)
        {
            _logger.LogInformation("Servicio de vencimiento de reservas detenido");
        }
    }

    private async Task EjecutarCicloAsync(CancellationToken detener)
    {
        try
        {
            var opciones = _opciones.CurrentValue;
            await using var scope = _scopes.CreateAsyncScope();
            var servicio = scope.ServiceProvider.GetRequiredService<IVencimientoReservasService>();
            await servicio.VencerPendientesAsync(opciones.Limite, opciones.MaximoLotesPorCiclo, detener);
        }
        catch (OperationCanceledException) when (detener.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fallo el ciclo de vencimiento de reservas; se reintentara en el siguiente intervalo");
        }
    }
}

public static class VencimientoReservasExtensions
{
    public static IServiceCollection AddVencimientoReservas(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<VencimientoReservasOptions>()
            .Bind(configuration.GetSection(VencimientoReservasOptions.Seccion))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddHostedService<VencimientoReservasWorker>();
        return services;
    }
}
