using ComercialNova.Application;
using ComercialNova.Application.Interfaces;
using ComercialNova.Infrastructure;
using ComercialNova.Tests.Fakes;
using Dapper;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace ComercialNova.Tests.Integration;

/// <summary>
/// Cada prueba trabaja sobre su propia base (copia de la plantilla), con los servicios reales de
/// Application e Infrastructure. Los IDs corresponden al orden de insercion de Comercial_Nova_Datos_Prueba.sql,
/// pero se resuelven por clave natural para no depender de ello.
/// </summary>
public abstract class PruebaIntegracionBase : IAsyncLifetime
{
    protected PruebaIntegracionBase(BaseDatosPruebaFixture fixture) => Fixture = fixture;

    protected BaseDatosPruebaFixture Fixture { get; }
    protected string NombreBase { get; private set; } = string.Empty;
    protected string Cadena { get; private set; } = string.Empty;
    private ServiceProvider? _proveedor;

    public virtual async Task InitializeAsync()
    {
        if (!Fixture.Disponible)
        {
            return;
        }

        NombreBase = await Fixture.CrearBaseAsync();
        Cadena = Fixture.CadenaPara(NombreBase, pooling: true);

        var configuracion = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:ComercialNova"] = Cadena,
                ["BaseDatos:LockTimeoutSegundos"] = "10"
            })
            .Build();

        var servicios = new ServiceCollection();
        servicios.AddLogging();
        servicios.AddApplication();
        servicios.AddInfrastructure(configuracion);
        servicios.AddScoped<UsuarioActualFalso>();
        servicios.AddScoped<IUsuarioActual>(sp => sp.GetRequiredService<UsuarioActualFalso>());
        _proveedor = servicios.BuildServiceProvider(validateScopes: true);
    }

    public virtual async Task DisposeAsync()
    {
        if (_proveedor is not null)
        {
            await _proveedor.DisposeAsync(); // libera el NpgsqlDataSource y su pool
        }

        if (Fixture.Disponible && NombreBase.Length > 0)
        {
            await Fixture.EliminarBaseAsync(NombreBase);
        }
    }

    protected void RequiereBase() => Skip.IfNot(Fixture.Disponible, Fixture.MotivoOmision);

    /// <summary>Crea un scope con el usuario indicado (por correo de los datos de prueba).</summary>
    protected async Task<(AsyncServiceScope Scope, T Servicio)> ServicioComoAsync<T>(string correo) where T : notnull
    {
        var usuarioId = await UsuarioIdAsync(correo);
        var scope = _proveedor!.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<UsuarioActualFalso>().UsuarioId = usuarioId;
        return (scope, scope.ServiceProvider.GetRequiredService<T>());
    }

    protected const string Vendedora = "andrea@comercialnova.example";
    protected const string Vendedor = "carlos@comercialnova.example";
    protected const string Bodeguero = "bodega@comercialnova.example";

    protected async Task<NpgsqlConnection> AbrirAsync()
    {
        var cn = new NpgsqlConnection(Fixture.CadenaPara(NombreBase));
        await cn.OpenAsync();
        return cn;
    }

    protected async Task<T> ConsultarAsync<T>(string sql, object? parametros = null)
    {
        await using var cn = await AbrirAsync();
        return await cn.QuerySingleAsync<T>(sql, parametros);
    }

    protected async Task<int> EjecutarAsync(string sql, object? parametros = null)
    {
        await using var cn = await AbrirAsync();
        return await cn.ExecuteAsync(sql, parametros);
    }

    protected Task<long> UsuarioIdAsync(string correo) =>
        ConsultarAsync<long>("SELECT usuario_id FROM nova.usuario WHERE correo = @correo", new { correo });

    protected Task<long> PedidoDemoAsync(string prefijo) =>
        ConsultarAsync<long>("SELECT pedido_id FROM nova.pedido WHERE observaciones LIKE @p", new { p = prefijo + ":%" });

    protected Task<long> ProductoIdAsync(string sku) =>
        ConsultarAsync<long>("SELECT producto_id FROM nova.producto WHERE sku = @sku", new { sku });

    protected Task<long> BodegaIdAsync(string nombre) =>
        ConsultarAsync<long>("SELECT bodega_id FROM nova.bodega WHERE nombre = @nombre", new { nombre });

    protected Task<long> ClienteIdAsync(string identificacion) =>
        ConsultarAsync<long>("SELECT cliente_id FROM nova.cliente WHERE identificacion = @identificacion", new { identificacion });

    protected Task<string> EstadoPedidoAsync(long pedidoId) =>
        ConsultarAsync<string>("SELECT estado FROM nova.pedido WHERE pedido_id = @pedidoId", new { pedidoId });

    protected Task<FilaStock> StockAsync(string sku, string bodega = "Bodega Principal") =>
        ConsultarAsync<FilaStock>("""
            SELECT cantidad_fisica AS CantidadFisica, cantidad_reservada AS CantidadReservada,
                   cantidad_disponible AS CantidadDisponible
            FROM nova.v_stock WHERE sku = @sku AND bodega = @bodega
            """, new { sku, bodega });

    /// <summary>Simula el paso del tiempo moviendo hacia atras las fechas de las reservas activas (solo en la base de prueba).</summary>
    protected Task ExpirarReservasAsync(long pedidoId) =>
        EjecutarAsync("""
            UPDATE nova.reserva_inventario
            SET fecha_reserva = now() - interval '2 hours', fecha_vencimiento = now() - interval '1 hour'
            WHERE pedido_id = @pedidoId AND estado = 'ACTIVA'
            """, new { pedidoId });

    protected async Task AfirmarInventarioNoNegativoAsync()
    {
        var negativos = await ConsultarAsync<long>(
            "SELECT count(*) FROM nova.v_stock WHERE cantidad_disponible < 0 OR cantidad_fisica < 0 OR cantidad_reservada < 0");
        Assert.Equal(0L, negativos);
    }

    public sealed class FilaStock
    {
        public int CantidadFisica { get; set; }
        public int CantidadReservada { get; set; }
        public int CantidadDisponible { get; set; }
    }
}
