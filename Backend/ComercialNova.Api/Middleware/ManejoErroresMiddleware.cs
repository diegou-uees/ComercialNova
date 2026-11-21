using ComercialNova.Application.Exceptions;

namespace ComercialNova.Api.Middleware;

/// <summary>Middleware global: registra la excepcion con ILogger y responde application/problem+json.</summary>
public sealed class ManejoErroresMiddleware
{
    private readonly RequestDelegate _siguiente;
    private readonly ILogger<ManejoErroresMiddleware> _logger;

    public ManejoErroresMiddleware(RequestDelegate siguiente, ILogger<ManejoErroresMiddleware> logger)
    {
        _siguiente = siguiente;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext contexto)
    {
        try
        {
            await _siguiente(contexto);
        }
        catch (OperationCanceledException) when (contexto.RequestAborted.IsCancellationRequested)
        {
            // El cliente cerro la conexion; no es un error del servidor.
            _logger.LogDebug("Solicitud cancelada por el cliente: {Ruta}", contexto.Request.Path);
            if (!contexto.Response.HasStarted)
            {
                contexto.Response.StatusCode = 499;
            }
        }
        catch (Exception ex)
        {
            var problema = FabricaProblemas.Crear(ex, contexto);
            var status = problema.Status ?? StatusCodes.Status500InternalServerError;

            if (status >= 500)
            {
                _logger.LogError(ex, "Error {Codigo} en {Metodo} {Ruta}", problema.Extensions["codigo"],
                    contexto.Request.Method, contexto.Request.Path);
            }
            else
            {
                _logger.LogWarning("Solicitud rechazada {Status} {Codigo} en {Metodo} {Ruta}: {Mensaje}", status,
                    (ex as AplicacionException)?.Codigo, contexto.Request.Method, contexto.Request.Path, ex.Message);
            }

            if (contexto.Response.HasStarted)
            {
                throw;
            }

            contexto.Response.Clear();
            contexto.Response.StatusCode = status;
            await contexto.Response.WriteAsJsonAsync(problema, problema.GetType(), options: null,
                contentType: "application/problem+json", cancellationToken: contexto.RequestAborted);
        }
    }
}
