using System.ComponentModel.DataAnnotations;

namespace ComercialNova.Infrastructure.Data;

/// <summary>Opciones de la seccion <c>BaseDatos</c> de appsettings.</summary>
public sealed class BaseDatosOptions
{
    public const string Seccion = "BaseDatos";
    public const string NombreCadenaConexion = "ComercialNova";

    /// <summary>
    /// Tiempo maximo que una transaccion espera un bloqueo de fila (<c>SET LOCAL lock_timeout</c>).
    /// Si se supera, PostgreSQL devuelve 55P03 y la API responde 409 CONCURRENCIA.
    /// </summary>
    [Range(1, 120)]
    public int LockTimeoutSegundos { get; set; } = 5;

    /// <summary>Timeout de cada comando.</summary>
    [Range(1, 600)]
    public int CommandTimeoutSegundos { get; set; } = 30;
}
