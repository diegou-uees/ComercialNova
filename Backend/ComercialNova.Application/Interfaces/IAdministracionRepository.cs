namespace ComercialNova.Application.Interfaces;
public sealed record UsuarioAdmin(long UsuarioId, long RolId, string NombreUsuario, string Nombre, string Correo, bool Activo, string Rol);
public sealed record RolAdmin(long RolId, string Nombre, string? Descripcion);
public sealed record ParametroAdmin(string Clave, string Valor, string? Descripcion);
public interface IAdministracionRepository
{
 Task<IEnumerable<UsuarioAdmin>> Usuarios(CancellationToken ct);
 Task<IEnumerable<RolAdmin>> Roles(CancellationToken ct);
 Task<IEnumerable<ParametroAdmin>> Parametros(CancellationToken ct);
 Task<long> Guardar(long actor, long? id, string usuario, string nombre, string correo, long rol, string? hash, CancellationToken ct);
 Task Estado(long actor, long id, bool activo, CancellationToken ct);
 Task Clave(long actor, long id, string hash, CancellationToken ct);
 Task Parametro(long actor, string clave, string valor, CancellationToken ct);
}
