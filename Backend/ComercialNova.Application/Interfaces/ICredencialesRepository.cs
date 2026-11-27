namespace ComercialNova.Application.Interfaces;
public sealed class CredencialUsuario
{
    public long UsuarioId { get; set; }
    public string NombreUsuario { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Correo { get; set; } = "";
    public string Rol { get; set; } = "";
    public string ClaveHash { get; set; } = "";
}
public interface ICredencialesRepository
{
    Task<CredencialUsuario?> BuscarAsync(string usuario, CancellationToken ct);
    Task<CredencialUsuario?> ObtenerAsync(long id, CancellationToken ct);
    Task<bool> CambiarAsync(long id, string anterior, string nuevo, CancellationToken ct);
}
