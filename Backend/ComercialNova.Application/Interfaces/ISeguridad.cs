namespace ComercialNova.Application.Interfaces;

/// <summary>Calcula y verifica hashes de contraseña. La implementación vive en la API (ASP.NET Core Identity).</summary>
public interface IHashClaves
{
    string Calcular(CredencialUsuario usuario, string clave);

    /// <summary>Devuelve false si la clave no coincide o si el hash guardado no tiene un formato válido.</summary>
    bool Verificar(CredencialUsuario usuario, string clave);
}

/// <summary>Emite el token de sesión del usuario. La implementación (JWT) vive en la API.</summary>
public interface IEmisorToken
{
    (string Token, DateTime ExpiraEn) Emitir(CredencialUsuario usuario);
}
