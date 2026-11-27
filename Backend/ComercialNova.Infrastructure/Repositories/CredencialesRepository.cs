using ComercialNova.Application.Interfaces;
using ComercialNova.Infrastructure.Data;
using Dapper;
namespace ComercialNova.Infrastructure.Repositories;
public sealed class CredencialesRepository(BaseDatos db) : ICredencialesRepository
{
    private const string Consulta = "SELECT u.usuario_id, u.nombre_usuario, u.nombre, u.correo, u.clave_hash, r.nombre AS rol FROM nova.usuario u JOIN nova.rol r ON r.rol_id=u.rol_id WHERE u.activo AND ";
    public Task<CredencialUsuario?> BuscarAsync(string usuario, CancellationToken ct) => db.ConsultarAsync(c => c.QuerySingleOrDefaultAsync<CredencialUsuario>(db.Comando(Consulta + (usuario.Contains('@') ? "lower(u.correo)=lower(@Usuario)" : "lower(u.nombre_usuario)=lower(@Usuario)"), new { Usuario=usuario }, ct)), ct);
    public Task<CredencialUsuario?> ObtenerAsync(long id, CancellationToken ct) => db.ConsultarAsync(c => c.QuerySingleOrDefaultAsync<CredencialUsuario>(db.Comando(Consulta + "u.usuario_id=@Id", new { Id=id }, ct)), ct);
    public Task<bool> CambiarAsync(long id, string anterior, string nuevo, CancellationToken ct) => db.EnTransaccionAsync(async (c,t) => await c.ExecuteAsync(db.Comando("UPDATE nova.usuario SET clave_hash=@Nuevo WHERE usuario_id=@Id AND activo AND clave_hash=@Anterior", new { Id=id, Anterior=anterior, Nuevo=nuevo }, ct,t)) == 1, ct);
}
