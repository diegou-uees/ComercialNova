using ComercialNova.Application.DTOs.Seguridad;
using ComercialNova.Application.Exceptions;
using ComercialNova.Application.Interfaces;

namespace ComercialNova.Application.Services;

/// <summary>Inicio de sesión, usuario actual y cambio de la propia contraseña.</summary>
public sealed class AuthService : IAuthService
{
    private readonly ICredencialesRepository _credenciales;
    private readonly IHashClaves _hash;
    private readonly IEmisorToken _tokens;
    private readonly IUsuarioActual _usuarioActual;

    public AuthService(ICredencialesRepository credenciales, IHashClaves hash, IEmisorToken tokens, IUsuarioActual usuarioActual)
    {
        _credenciales = credenciales;
        _hash = hash;
        _tokens = tokens;
        _usuarioActual = usuarioActual;
    }

    public async Task<SesionIniciada> IniciarSesionAsync(string usuario, string clave, CancellationToken ct)
    {
        var u = await _credenciales.BuscarAsync(usuario.Trim(), ct);
        // Mismo mensaje si el usuario no existe o si la clave no coincide: no revela qué usuarios existen.
        if (u is null || !_hash.Verificar(u, clave))
            throw new NoAutenticadoException("Usuario o contraseña incorrectos.");
        var (token, expiraEn) = _tokens.Emitir(u);
        return new SesionIniciada(token, expiraEn, UsuarioPublico.Desde(u));
    }

    public async Task<UsuarioPublico> ObtenerActualAsync(CancellationToken ct) =>
        UsuarioPublico.Desde(await CredencialActualAsync(ct));

    public async Task CambiarClaveAsync(string claveActual, string claveNueva, CancellationToken ct)
    {
        var u = await CredencialActualAsync(ct);
        if (!_hash.Verificar(u, claveActual))
            throw Invalido("claveActual", "Contraseña actual incorrecta.");
        if (claveActual == claveNueva)
            throw Invalido("claveNueva", "La nueva contraseña debe ser diferente.");
        // El repositorio compara con el hash leído: si otra sesión la cambió entre medio, no se pisa.
        if (!await _credenciales.CambiarAsync(u.UsuarioId, u.ClaveHash, _hash.Calcular(u, claveNueva), ct))
            throw new ConflictoException("CLAVE_CAMBIADA", "La contraseña cambió. Intente nuevamente.");
    }

    private async Task<CredencialUsuario> CredencialActualAsync(CancellationToken ct) =>
        await _credenciales.ObtenerAsync(_usuarioActual.UsuarioIdRequerido(), ct) ?? throw new NoAutenticadoException();

    private static ValidacionException Invalido(string campo, string mensaje) =>
        new(new Dictionary<string, string[]> { [campo] = new[] { mensaje } }, mensaje);
}
