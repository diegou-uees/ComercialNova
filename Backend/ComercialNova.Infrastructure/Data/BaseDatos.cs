using System.Data;
using ComercialNova.Application.Exceptions;
using Dapper;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;

namespace ComercialNova.Infrastructure.Data;

/// <summary>
/// Punto unico de acceso a PostgreSQL: abre conexiones del <see cref="NpgsqlDataSource"/>, ejecuta
/// transacciones explicitas en READ COMMITTED y traduce los errores de PostgreSQL.
/// </summary>
public sealed class BaseDatos
{
    private readonly NpgsqlDataSource _dataSource;
    private readonly BaseDatosOptions _opciones;
    private readonly ILogger<BaseDatos> _logger;

    public BaseDatos(NpgsqlDataSource dataSource, IOptions<BaseDatosOptions> opciones, ILogger<BaseDatos> logger)
    {
        _dataSource = dataSource;
        _opciones = opciones.Value;
        _logger = logger;
    }

    public int CommandTimeout => _opciones.CommandTimeoutSegundos;

    public CommandDefinition Comando(string sql, object? parametros, CancellationToken ct, IDbTransaction? tx = null) =>
        new(sql, parametros, tx, CommandTimeout, cancellationToken: ct);

    /// <summary>Ejecuta lecturas sin transaccion explicita (cada sentencia es atomica).</summary>
    public async Task<T> ConsultarAsync<T>(Func<NpgsqlConnection, Task<T>> consulta, CancellationToken ct)
    {
        try
        {
            await using var conexion = await _dataSource.OpenConnectionAsync(ct);
            return await consulta(conexion);
        }
        catch (PostgresException ex) when (TraductorErroresPostgres.IntentarTraducir(ex, out var traducida))
        {
            throw traducida!;
        }
        catch (NpgsqlException ex) when (ex is not PostgresException)
        {
            throw NoDisponible(ex);
        }
    }

    /// <summary>
    /// Ejecuta <paramref name="trabajo"/> en una transaccion READ COMMITTED con <c>lock_timeout</c> local.
    /// READ COMMITTED es intencional: el UPDATE condicional de <c>nova.confirmar_reserva</c> reevalua el
    /// disponible sobre la ultima version confirmada de la fila tras esperar el bloqueo.
    /// </summary>
    public async Task<T> EnTransaccionAsync<T>(Func<NpgsqlConnection, NpgsqlTransaction, Task<T>> trabajo, CancellationToken ct)
    {
        try
        {
            await using var conexion = await _dataSource.OpenConnectionAsync(ct);
            await using var transaccion = await conexion.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
            try
            {
                await conexion.ExecuteAsync(Comando(
                    "SELECT set_config('lock_timeout', @Valor, true)",
                    new { Valor = $"{_opciones.LockTimeoutSegundos}s" }, ct, transaccion));

                var resultado = await trabajo(conexion, transaccion);
                await transaccion.CommitAsync(ct);
                return resultado;
            }
            catch
            {
                await RevertirAsync(transaccion);
                throw;
            }
        }
        catch (PostgresException ex) when (TraductorErroresPostgres.IntentarTraducir(ex, out var traducida))
        {
            throw traducida!;
        }
        catch (NpgsqlException ex) when (ex is not PostgresException)
        {
            throw NoDisponible(ex);
        }
    }

    public Task EnTransaccionAsync(Func<NpgsqlConnection, NpgsqlTransaction, Task> trabajo, CancellationToken ct) =>
        EnTransaccionAsync<bool>(async (c, t) =>
        {
            await trabajo(c, t);
            return true;
        }, ct);

    private async Task RevertirAsync(NpgsqlTransaction transaccion)
    {
        try
        {
            if (transaccion.Connection is not null)
            {
                await transaccion.RollbackAsync(CancellationToken.None);
            }
        }
        catch (Exception ex)
        {
            // La conexion puede estar rota; PostgreSQL revierte igualmente al cerrarse.
            _logger.LogWarning(ex, "No se pudo revertir la transaccion explicitamente");
        }
    }

    private ServicioNoDisponibleException NoDisponible(NpgsqlException ex)
    {
        _logger.LogError(ex, "Error de comunicacion con PostgreSQL");
        return new ServicioNoDisponibleException(ex);
    }
}
