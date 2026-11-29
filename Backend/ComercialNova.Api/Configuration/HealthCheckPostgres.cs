using ComercialNova.Application.Interfaces;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ComercialNova.Api.Configuration;

/// <summary>Comprueba conexion a PostgreSQL y existencia de las funciones de nova.</summary>
public sealed class HealthCheckPostgres : IHealthCheck
{
    private readonly IEstadoBaseDatos _estado;

    public HealthCheckPostgres(IEstadoBaseDatos estado) => _estado = estado;

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
        await _estado.PuedeConectarAsync(cancellationToken)
            ? HealthCheckResult.Healthy("PostgreSQL disponible y esquema nova presente.")
            : HealthCheckResult.Unhealthy("PostgreSQL no disponible o esquema nova incompleto.");
}
