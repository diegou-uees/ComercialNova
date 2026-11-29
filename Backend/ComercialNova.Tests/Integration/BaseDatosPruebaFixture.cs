using Dapper;
using Npgsql;
using Xunit;

namespace ComercialNova.Tests.Integration;

/// <summary>
/// Crea una base PLANTILLA temporal ejecutando los scripts originales (esquema + datos de prueba).
/// Cada prueba recibe una copia propia (<c>CREATE DATABASE ... TEMPLATE</c>), que se elimina al terminar.
///
/// Aislamiento: solo se usa la variable de entorno <see cref="VariableEntorno"/>, nunca la cadena de la API.
/// La conexion indicada solo se usa para crear y eliminar bases con prefijo <see cref="Prefijo"/>;
/// no se lee ni se modifica ninguna otra base. Si la variable no existe, las pruebas de integracion se omiten.
/// </summary>
public sealed class BaseDatosPruebaFixture : IAsyncLifetime
{
    public const string VariableEntorno = "COMERCIALNOVA_TEST_ADMIN_CONNECTION";
    public const string Prefijo = "cn_it_";

    private string? _cadenaAdmin;
    private string? _plantilla;

    public bool Disponible => _plantilla is not null;

    public string MotivoOmision { get; private set; } =
        $"Defina {VariableEntorno} (usuario con permiso CREATEDB) para ejecutar las pruebas de integracion.";

    public async Task InitializeAsync()
    {
        var cadena = Environment.GetEnvironmentVariable(VariableEntorno);
        if (string.IsNullOrWhiteSpace(cadena))
        {
            return;
        }

        _cadenaAdmin = new NpgsqlConnectionStringBuilder(cadena) { Pooling = false }.ConnectionString;
        var plantilla = $"{Prefijo}tpl_{Guid.NewGuid():N}";

        await EjecutarAdminAsync($"CREATE DATABASE \"{plantilla}\"");
        try
        {
            await using (var cn = new NpgsqlConnection(CadenaPara(plantilla)))
            {
                await cn.OpenAsync();
                foreach (var script in new[] { "Comercial_Nova_PostgreSQL.sql", "Comercial_Nova_Datos_Prueba.sql" })
                {
                    var sql = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Sql", script));
                    await cn.ExecuteAsync(new CommandDefinition(sql, commandTimeout: 120));
                }
            }

            _plantilla = plantilla;
        }
        catch (Exception ex)
        {
            await EjecutarAdminAsync($"DROP DATABASE IF EXISTS \"{plantilla}\" WITH (FORCE)");
            MotivoOmision = $"No se pudo preparar la base plantilla: {ex.Message}";
        }
    }

    public async Task DisposeAsync()
    {
        if (_plantilla is not null)
        {
            await EjecutarAdminAsync($"DROP DATABASE IF EXISTS \"{_plantilla}\" WITH (FORCE)");
        }
    }

    /// <summary>Crea una base nueva copiada de la plantilla y devuelve su nombre.</summary>
    public async Task<string> CrearBaseAsync()
    {
        var nombre = $"{Prefijo}{Guid.NewGuid():N}";
        await EjecutarAdminAsync($"CREATE DATABASE \"{nombre}\" TEMPLATE \"{_plantilla}\"");
        return nombre;
    }

    public Task EliminarBaseAsync(string nombre)
    {
        if (!nombre.StartsWith(Prefijo, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Solo se eliminan bases creadas por las pruebas.");
        }

        return EjecutarAdminAsync($"DROP DATABASE IF EXISTS \"{nombre}\" WITH (FORCE)");
    }

    public string CadenaPara(string baseDatos, bool pooling = false) =>
        new NpgsqlConnectionStringBuilder(_cadenaAdmin) { Database = baseDatos, Pooling = pooling }.ConnectionString;

    // Los nombres se generan internamente (prefijo + GUID); no hay entrada externa en estas sentencias.
    private async Task EjecutarAdminAsync(string sql)
    {
        await using var cn = new NpgsqlConnection(_cadenaAdmin);
        await cn.OpenAsync();
        await cn.ExecuteAsync(sql);
    }
}

[CollectionDefinition(Nombre)]
public sealed class ColeccionBaseDatos : ICollectionFixture<BaseDatosPruebaFixture>
{
    public const string Nombre = "PostgreSQL de pruebas";
}
