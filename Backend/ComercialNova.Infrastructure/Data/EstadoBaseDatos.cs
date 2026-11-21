using ComercialNova.Application.Interfaces;
using Dapper;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace ComercialNova.Infrastructure.Data;

public sealed class EstadoBaseDatos : IEstadoBaseDatos
{
    private readonly NpgsqlDataSource _dataSource;
    private readonly ILogger<EstadoBaseDatos> _logger;

    public EstadoBaseDatos(NpgsqlDataSource dataSource, ILogger<EstadoBaseDatos> logger)
    {
        _dataSource = dataSource;
        _logger = logger;
    }

    public async Task<bool> PuedeConectarAsync(CancellationToken ct)
    {
        try
        {
            await using var conexion = await _dataSource.OpenConnectionAsync(ct);
            // Comprueba tambien que el esquema y la funcion clave existen.
            var existe = await conexion.ExecuteScalarAsync<bool>(new CommandDefinition(
                "SELECT to_regprocedure('nova.confirmar_reserva(bigint)') IS NOT NULL", cancellationToken: ct));
            return existe;
        }
        catch (Exception ex) when (ex is NpgsqlException or TimeoutException)
        {
            _logger.LogWarning(ex, "Verificacion de salud de PostgreSQL fallida");
            return false;
        }
    }
}
