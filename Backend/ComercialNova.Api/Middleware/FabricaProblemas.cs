using System.Diagnostics;
using ComercialNova.Application.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace ComercialNova.Api.Middleware;

/// <summary>
/// Convierte excepciones en <see cref="ProblemDetails"/> (RFC 7807). Para errores 5xx nunca incluye
/// el mensaje tecnico: ni SQL, ni cadenas de conexion, ni detalles de PostgreSQL.
/// </summary>
public static class FabricaProblemas
{
    public const string MensajeInterno = "Ocurrio un error interno. Consulte con soporte indicando el traceId.";

    public static ProblemDetails Crear(Exception excepcion, HttpContext contexto)
    {
        var problema = excepcion switch
        {
            ValidacionException v => new ValidationProblemDetails(v.Errores.ToDictionary(e => e.Key, e => e.Value))
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Datos invalidos",
                Detail = v.Message
            },
            RecursoNoEncontradoException n => Basico(StatusCodes.Status404NotFound, "Recurso no encontrado", n.Message),
            StockInsuficienteException s => ConStock(s),
            VersionDesactualizadaException v => ConVersion(v),
            ConflictoException c => Basico(StatusCodes.Status409Conflict, "Conflicto", c.Message),
            NoAutenticadoException a => Basico(StatusCodes.Status401Unauthorized, "No autenticado", a.Message),
            ServicioNoDisponibleException d => Basico(StatusCodes.Status503ServiceUnavailable, "Servicio no disponible", d.Message),
            _ => Basico(StatusCodes.Status500InternalServerError, "Error interno", MensajeInterno)
        };

        problema.Instance = contexto.Request.Path;
        problema.Extensions["codigo"] = excepcion is AplicacionException app ? app.Codigo : "ERROR_INTERNO";
        problema.Extensions["traceId"] = Activity.Current?.Id ?? contexto.TraceIdentifier;
        return problema;
    }

    private static ProblemDetails Basico(int status, string titulo, string detalle) =>
        new() { Status = status, Title = titulo, Detail = detalle };

    private static ProblemDetails ConVersion(VersionDesactualizadaException v)
    {
        var problema = Basico(StatusCodes.Status409Conflict, "Version desactualizada", v.Message);
        problema.Extensions["versionEnviada"] = v.VersionEnviada;
        problema.Extensions["versionActual"] = v.VersionActual;
        return problema;
    }

    private static ProblemDetails ConStock(StockInsuficienteException s)
    {
        var problema = Basico(StatusCodes.Status409Conflict, "Stock insuficiente", s.Message);
        problema.Extensions["producto"] = new
        {
            productoId = s.ProductoId,
            sku = s.Sku,
            nombre = s.NombreProducto,
            bodegaId = s.BodegaId,
            cantidadSolicitada = s.CantidadSolicitada,
            cantidadDisponible = s.CantidadDisponible
        };
        return problema;
    }
}
