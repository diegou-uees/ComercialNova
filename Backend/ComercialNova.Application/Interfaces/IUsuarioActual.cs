using ComercialNova.Application.Exceptions;

namespace ComercialNova.Application.Interfaces;

/// <summary>
/// Identidad del usuario que ejecuta la operacion. La API la obtiene del token JWT validado;
/// nunca del cuerpo de la solicitud.
/// </summary>
public interface IUsuarioActual
{
    long? UsuarioId { get; }
    string? Rol { get; }
}

public static class UsuarioActualExtensions
{
    public static long UsuarioIdRequerido(this IUsuarioActual usuario) =>
        usuario.UsuarioId ?? throw new NoAutenticadoException();
}
