using System.Globalization;
using ComercialNova.Application.DTOs.Seguridad;
using ComercialNova.Application.Exceptions;
using ComercialNova.Application.Interfaces;

namespace ComercialNova.Application.Services;

/// <summary>Usuarios, roles y parámetros operativos. Cada cambio queda auditado con el usuario que lo hizo.</summary>
public sealed class AdministracionService : IAdministracionService
{
    private static readonly string[] ZonasHorarias = { "America/Guayaquil", "Pacific/Galapagos", "UTC" };

    /// <summary>Rango permitido de cada parámetro numérico.</summary>
    private static readonly Dictionary<string, (int Minimo, int Maximo)> LimitesParametros = new()
    {
        ["RESERVA_MINUTOS"] = (1, 1440),
        ["STOCK_BAJO_UMBRAL"] = (0, 10000),
        ["ALERTA_VENCIMIENTO_MINUTOS"] = (1, 1440),
        ["DASHBOARD_MAX_PAGINAS"] = (1, 20),
        ["RESERVAS_MAX_PEDIDOS"] = (1, 200),
    };

    private readonly IAdministracionRepository _administracion;
    private readonly IHashClaves _hash;
    private readonly IUsuarioActual _usuarioActual;

    public AdministracionService(IAdministracionRepository administracion, IHashClaves hash, IUsuarioActual usuarioActual)
    {
        _administracion = administracion;
        _hash = hash;
        _usuarioActual = usuarioActual;
    }

    private long Actor => _usuarioActual.UsuarioIdRequerido();

    public Task<IEnumerable<UsuarioAdmin>> ListarUsuariosAsync(CancellationToken ct) => _administracion.Usuarios(ct);

    public async Task<UsuarioAdmin> ObtenerUsuarioAsync(long usuarioId, CancellationToken ct) =>
        (await _administracion.Usuarios(ct)).FirstOrDefault(u => u.UsuarioId == usuarioId)
        ?? throw new RecursoNoEncontradoException("Usuario", usuarioId);

    public Task<IEnumerable<RolAdmin>> ListarRolesAsync(CancellationToken ct) => _administracion.Roles(ct);

    public Task<long> CrearUsuarioAsync(GuardarUsuarioRequest s, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(s.Clave))
            throw Invalido("clave", "Ingrese una contraseña inicial.");
        return _administracion.Guardar(Actor, null, s.NombreUsuario.ToLowerInvariant(), s.Nombre.Trim(),
            s.Correo.Trim().ToLowerInvariant(), s.RolId, Hash(s.Clave), ct);
    }

    public Task EditarUsuarioAsync(long usuarioId, GuardarUsuarioRequest s, CancellationToken ct) =>
        _administracion.Guardar(Actor, usuarioId, s.NombreUsuario.ToLowerInvariant(), s.Nombre.Trim(),
            s.Correo.Trim().ToLowerInvariant(), s.RolId, null, ct);

    public Task CambiarEstadoAsync(long usuarioId, bool activo, CancellationToken ct) =>
        _administracion.Estado(Actor, usuarioId, activo, ct);

    public Task RestablecerClaveAsync(long usuarioId, string clave, CancellationToken ct) =>
        _administracion.Clave(Actor, usuarioId, Hash(clave), ct);

    public Task<IEnumerable<ParametroAdmin>> ListarParametrosAsync(CancellationToken ct) => _administracion.Parametros(ct);

    public async Task<ParametroAdmin> ObtenerParametroAsync(string clave, CancellationToken ct) =>
        (await _administracion.Parametros(ct)).FirstOrDefault(p => p.Clave == clave)
        ?? throw new RecursoNoEncontradoException("Parámetro", clave);

    public Task ActualizarParametroAsync(string clave, string valor, CancellationToken ct)
    {
        valor = valor.Trim();
        if (clave == "ZONA_HORARIA")
        {
            if (!ZonasHorarias.Contains(valor))
                throw Invalido("valor", "Zona horaria no admitida.");
        }
        else
        {
            if (!LimitesParametros.TryGetValue(clave, out var limites)
                || !int.TryParse(valor, out var n) || n < limites.Minimo || n > limites.Maximo)
                throw Invalido("valor", "Parámetro o valor fuera del rango permitido.");
            valor = n.ToString(CultureInfo.InvariantCulture);
        }
        return _administracion.Parametro(Actor, clave, valor, ct);
    }

    // El hash no depende del usuario: PasswordHasher solo usa la instancia como contexto.
    private string Hash(string clave) => _hash.Calcular(new CredencialUsuario(), clave);

    private static ValidacionException Invalido(string campo, string mensaje) =>
        new(new Dictionary<string, string[]> { [campo] = new[] { mensaje } }, mensaje);
}
