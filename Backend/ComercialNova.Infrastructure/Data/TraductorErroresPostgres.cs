using System.Globalization;
using System.Text.RegularExpressions;
using ComercialNova.Application.Exceptions;
using Npgsql;

namespace ComercialNova.Infrastructure.Data;

/// <summary>
/// Convierte excepciones de PostgreSQL en errores de aplicacion.
/// Las funciones de <c>nova</c> lanzan todas SQLSTATE P0001, por lo que se clasifican por el texto exacto
/// del mensaje definido en <c>Comercial_Nova_PostgreSQL.sql</c>. Un mensaje no reconocido NO se traduce
/// (termina como 500): no se asume que todo error de base de datos sea un conflicto.
/// </summary>
public static class TraductorErroresPostgres
{
    public const string RaiseException = "P0001";

    /// <summary>
    /// UNIQUE(detalle_id) de nova.reserva_inventario. Impide volver a reservar un pedido RESERVA_VENCIDA
    /// aunque confirmar_reserva acepte ese estado (inconsistencia del modelo, ver docs/ANALISIS_MODELO.md).
    /// </summary>
    public const string RestriccionReservaPorDetalle = "reserva_inventario_detalle_id_key";

    private static readonly Regex PatronStock = new(
        @"^STOCK_INSUFICIENTE producto (?<producto>\d+), bodega (?<bodega>\d+)",
        RegexOptions.CultureInvariant | RegexOptions.Compiled, TimeSpan.FromMilliseconds(200));

    private static readonly (string Prefijo, Func<string, PostgresException, AplicacionException> Crear)[] ReglasMensaje =
    {
        ("Pedido inexistente o estado no permite reservar",
            (m, e) => new EstadoInvalidoException("El pedido no existe o su estado no permite reservar.", e)),
        ("Pedido sin productos",
            (m, e) => new ConflictoException("PEDIDO_SIN_PRODUCTOS", "El pedido no tiene productos.", e)),
        ("Existen reservas activas",
            (m, e) => new ConflictoException("RESERVA_ACTIVA_EXISTENTE", "El pedido ya tiene reservas activas.", e)),
        ("Pedido no esta reservado",
            (m, e) => new EstadoInvalidoException("El pedido no esta reservado; no se puede pagar.", e)),
        ("Reserva incompleta o vencida: no cobrar",
            (m, e) => new ConflictoException("RESERVA_NO_VIGENTE",
                "La reserva del pedido esta incompleta o vencida. No se registro el pago; confirme una nueva reserva.", e)),
        ("Pedido no esta facturado",
            (m, e) => new EstadoInvalidoException("El pedido no esta facturado; no se puede entregar.", e)),
        ("Sin reserva activa",
            (m, e) => new ConflictoException("SIN_RESERVA_ACTIVA", "El pedido no tiene reservas activas para entregar.", e)),
        ("No se puede cancelar pedido pagado",
            (m, e) => new EstadoInvalidoException("No se puede cancelar un pedido pagado, facturado o entregado.", e)),
        ("Configurar RESERVA_MINUTOS",
            (m, e) => new ConfiguracionException("Parametro RESERVA_MINUTOS ausente o invalido en nova.parametro.", e)),
        ("Inconsistencia de inventario",
            (m, e) => new IntegridadDatosException(m, e)),
        ("Reserva inconsistente",
            (m, e) => new IntegridadDatosException(m, e)),
    };

    /// <summary>Intenta traducir la excepcion. Devuelve false si debe propagarse sin cambios.</summary>
    public static bool IntentarTraducir(PostgresException ex, out AplicacionException? traducida)
    {
        traducida = ex.SqlState switch
        {
            RaiseException => TraducirMensajeNegocio(ex),
            PostgresErrorCodes.SerializationFailure or PostgresErrorCodes.DeadlockDetected =>
                new ConcurrenciaException("Otra transaccion modifico los mismos datos. Intente nuevamente.", ex),
            PostgresErrorCodes.LockNotAvailable =>
                new ConcurrenciaException("Los datos estan bloqueados por otra operacion en curso. Intente nuevamente.", ex),
            PostgresErrorCodes.UniqueViolation when ex.ConstraintName == RestriccionReservaPorDetalle =>
                new ConflictoException("RESERVA_NO_RENOVABLE",
                    "El pedido ya tuvo una reserva vencida y el modelo actual no permite reservarlo de nuevo. " +
                    "No se modifico el inventario. Cancele este pedido y registre uno nuevo.", ex),
            PostgresErrorCodes.UniqueViolation =>
                new ConflictoException("DUPLICADO", "El registro ya existe.", ex),
            PostgresErrorCodes.ForeignKeyViolation =>
                new ValidacionException(new Dictionary<string, string[]>
                    { ["referencia"] = new[] { "Uno de los registros referenciados no existe." } }, interna: ex),
            PostgresErrorCodes.CheckViolation or PostgresErrorCodes.NotNullViolation
                or PostgresErrorCodes.StringDataRightTruncation or PostgresErrorCodes.NumericValueOutOfRange
                or PostgresErrorCodes.InvalidTextRepresentation =>
                new ValidacionException(new Dictionary<string, string[]>
                    { ["datos"] = new[] { "Los datos no cumplen las restricciones de la base de datos." } }, interna: ex),
            _ => null
        };

        return traducida is not null;
    }

    /// <summary>Extrae producto y bodega del mensaje de <c>nova.confirmar_reserva</c>.</summary>
    public static bool EsStockInsuficiente(PostgresException ex, out long productoId, out long bodegaId)
    {
        productoId = 0;
        bodegaId = 0;
        if (ex.SqlState != RaiseException)
        {
            return false;
        }

        var coincidencia = PatronStock.Match(ex.MessageText ?? string.Empty);
        if (!coincidencia.Success)
        {
            return false;
        }

        productoId = long.Parse(coincidencia.Groups["producto"].Value, CultureInfo.InvariantCulture);
        bodegaId = long.Parse(coincidencia.Groups["bodega"].Value, CultureInfo.InvariantCulture);
        return true;
    }

    private static AplicacionException? TraducirMensajeNegocio(PostgresException ex)
    {
        if (EsStockInsuficiente(ex, out var productoId, out var bodegaId))
        {
            return new StockInsuficienteException(productoId, bodegaId, ex);
        }

        var mensaje = ex.MessageText ?? string.Empty;
        foreach (var (prefijo, crear) in ReglasMensaje)
        {
            if (mensaje.StartsWith(prefijo, StringComparison.Ordinal))
            {
                return crear(mensaje, ex);
            }
        }

        return null;
    }
}
