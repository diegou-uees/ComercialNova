namespace ComercialNova.Application.Exceptions;

/// <summary>
/// Base de los errores esperados de la aplicacion. <see cref="Codigo"/> es estable y lo consume el cliente;
/// el mensaje es legible y no contiene SQL ni datos de conexion.
/// </summary>
public abstract class AplicacionException : Exception
{
    protected AplicacionException(string codigo, string mensaje, Exception? interna = null)
        : base(mensaje, interna)
    {
        Codigo = codigo;
    }

    public string Codigo { get; }
}

/// <summary>Datos de entrada invalidos (HTTP 400).</summary>
public sealed class ValidacionException : AplicacionException
{
    public ValidacionException(IReadOnlyDictionary<string, string[]> errores,
        string mensaje = "Los datos enviados no son validos.", Exception? interna = null)
        : base("VALIDACION", mensaje, interna)
    {
        Errores = errores;
    }

    public ValidacionException(string campo, string error)
        : this(new Dictionary<string, string[]> { [campo] = new[] { error } })
    {
    }

    public IReadOnlyDictionary<string, string[]> Errores { get; }
}

/// <summary>Recurso inexistente (HTTP 404).</summary>
public sealed class RecursoNoEncontradoException : AplicacionException
{
    public RecursoNoEncontradoException(string recurso, object id)
        : base("NO_ENCONTRADO", $"{recurso} {id} no existe.")
    {
        Recurso = recurso;
        Id = id;
    }

    public string Recurso { get; }
    public object Id { get; }
}

/// <summary>Conflicto con el estado actual del recurso (HTTP 409).</summary>
public class ConflictoException : AplicacionException
{
    public ConflictoException(string codigo, string mensaje, Exception? interna = null)
        : base(codigo, mensaje, interna)
    {
    }
}

/// <summary>Transicion de estado de pedido no permitida (HTTP 409).</summary>
public sealed class EstadoInvalidoException : ConflictoException
{
    public EstadoInvalidoException(string mensaje, Exception? interna = null)
        : base("ESTADO_INVALIDO", mensaje, interna)
    {
    }
}

/// <summary>Bloqueo, interbloqueo o fallo de serializacion entre transacciones (HTTP 409, reintentable).</summary>
public sealed class ConcurrenciaException : ConflictoException
{
    public ConcurrenciaException(string mensaje, Exception? interna = null)
        : base("CONCURRENCIA", mensaje, interna)
    {
    }
}

/// <summary>
/// Control optimista: el registro cambio desde que el usuario lo leyo (HTTP 409). El cliente debe recargar
/// los datos actuales y decidir si vuelve a aplicar sus cambios.
/// </summary>
public sealed class VersionDesactualizadaException : ConflictoException
{
    public VersionDesactualizadaException(string recurso, long id, int versionEnviada, int versionActual)
        : base("VERSION_DESACTUALIZADA",
            $"Otro usuario modifico {recurso.ToLowerInvariant()} {id} mientras usted lo editaba " +
            $"(version {versionEnviada}, ahora {versionActual}). Recargue los datos y vuelva a intentarlo.")
    {
        VersionEnviada = versionEnviada;
        VersionActual = versionActual;
    }

    public int VersionEnviada { get; }
    public int VersionActual { get; }
}

/// <summary>Stock insuficiente al reservar (HTTP 409).</summary>
public sealed class StockInsuficienteException : ConflictoException
{
    public StockInsuficienteException(long productoId, long bodegaId, Exception? interna = null)
        : this(productoId, bodegaId, null, null, null, null, interna)
    {
    }

    public StockInsuficienteException(long productoId, long bodegaId, string? sku, string? nombreProducto,
        int? cantidadSolicitada, int? cantidadDisponible, Exception? interna = null)
        : base("STOCK_INSUFICIENTE", ConstruirMensaje(productoId, sku, nombreProducto, cantidadSolicitada, cantidadDisponible), interna)
    {
        ProductoId = productoId;
        BodegaId = bodegaId;
        Sku = sku;
        NombreProducto = nombreProducto;
        CantidadSolicitada = cantidadSolicitada;
        CantidadDisponible = cantidadDisponible;
    }

    public long ProductoId { get; }
    public long BodegaId { get; }
    public string? Sku { get; }
    public string? NombreProducto { get; }
    public int? CantidadSolicitada { get; }
    public int? CantidadDisponible { get; }

    /// <summary>Indica si ya se consulto el detalle de existencias tras el rollback.</summary>
    public bool TieneDetalle => CantidadDisponible.HasValue;

    private static string ConstruirMensaje(long productoId, string? sku, string? nombre, int? solicitada, int? disponible)
    {
        var producto = sku is null ? $"producto {productoId}" : $"{sku} ({nombre})";
        return disponible is null
            ? $"Stock insuficiente para {producto}. No se reservo ningun producto del pedido."
            : $"Stock insuficiente para {producto}: solicitado {solicitada}, disponible {disponible}. No se reservo ningun producto del pedido.";
    }
}

/// <summary>El usuario autenticado no pudo resolverse (HTTP 401).</summary>
public sealed class NoAutenticadoException : AplicacionException
{
    public NoAutenticadoException(string mensaje = "Se requiere un usuario autenticado y activo.")
        : base("NO_AUTENTICADO", mensaje)
    {
    }
}

/// <summary>Base de datos no disponible (HTTP 503).</summary>
public sealed class ServicioNoDisponibleException : AplicacionException
{
    public ServicioNoDisponibleException(Exception? interna = null)
        : base("SERVICIO_NO_DISPONIBLE", "La base de datos no esta disponible. Intente nuevamente.", interna)
    {
    }
}

/// <summary>Inconsistencia de datos detectada por la base (HTTP 500, requiere revision tecnica).</summary>
public sealed class IntegridadDatosException : AplicacionException
{
    public IntegridadDatosException(string mensajeTecnico, Exception? interna = null)
        : base("INTEGRIDAD_DATOS", mensajeTecnico, interna)
    {
    }
}

/// <summary>Configuracion faltante o invalida (HTTP 500).</summary>
public sealed class ConfiguracionException : AplicacionException
{
    public ConfiguracionException(string mensajeTecnico, Exception? interna = null)
        : base("CONFIGURACION", mensajeTecnico, interna)
    {
    }
}
