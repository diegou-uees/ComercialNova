using ComercialNova.Application.Interfaces;
using ComercialNova.Infrastructure.Data;
using ComercialNova.Infrastructure.Repositories;
using Dapper;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace ComercialNova.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Registra el acceso a PostgreSQL. La cadena se lee de <c>ConnectionStrings:ComercialNova</c>
    /// (appsettings, variable de entorno <c>ConnectionStrings__ComercialNova</c> o user-secrets).
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Mapea columnas snake_case (producto_id) a propiedades PascalCase (ProductoId).
        DefaultTypeMap.MatchNamesWithUnderscores = true;

        services.AddOptions<BaseDatosOptions>()
            .Bind(configuration.GetSection(BaseDatosOptions.Seccion))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton(sp =>
        {
            var cadena = configuration.GetConnectionString(BaseDatosOptions.NombreCadenaConexion);
            if (string.IsNullOrWhiteSpace(cadena))
            {
                throw new InvalidOperationException(
                    $"Falta la cadena de conexion '{BaseDatosOptions.NombreCadenaConexion}'. " +
                    "Configurela con user-secrets o con la variable de entorno ConnectionStrings__ComercialNova.");
            }

            var builder = new NpgsqlDataSourceBuilder(cadena);

var cs = new NpgsqlConnectionStringBuilder(cadena);

Console.WriteLine("===== DIAGNOSTICO POSTGRESQL =====");
Console.WriteLine($"Servidor: {cs.Host}");
Console.WriteLine($"Puerto: {cs.Port}");
Console.WriteLine($"Base de datos: {cs.Database}");
Console.WriteLine($"Usuario: {cs.Username}");
Console.WriteLine($"Password configurado: {!string.IsNullOrWhiteSpace(cs.Password)}");
Console.WriteLine("==================================");

            builder.UseLoggerFactory(sp.GetRequiredService<ILoggerFactory>());
            return builder.Build();
        });

        services.AddSingleton<BaseDatos>();
        services.AddSingleton<IEstadoBaseDatos, EstadoBaseDatos>();

        services.AddScoped<IProductoRepository, ProductoRepository>();
        services.AddScoped<IClienteRepository, ClienteRepository>();
        services.AddScoped<IBodegaRepository, BodegaRepository>();
        services.AddScoped<IInventarioRepository, InventarioRepository>();
        services.AddScoped<IPedidoRepository, PedidoRepository>();
        services.AddScoped<IOperacionesPedidoRepository, OperacionesPedidoRepository>();
        services.AddScoped<IFacturaRepository, FacturaRepository>();
        services.AddScoped<IUsuarioRepository, UsuarioRepository>();
        services.AddScoped<ICredencialesRepository, CredencialesRepository>();
        services.AddScoped<IAdministracionRepository, AdministracionRepository>();
        services.AddScoped<IMovimientoManualRepository, MovimientoManualRepository>();
        return services;
    }
}
