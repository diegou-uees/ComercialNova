using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace ComercialNova.Tests.Integration;

/// <summary>Pruebas de extremo a extremo por HTTP: autenticacion, autorizacion por rol y formato de errores.</summary>
[Collection(ColeccionBaseDatos.Nombre)]
public sealed class ApiHttpTests : PruebaIntegracionBase
{
    private const string Emisor = "comercialnova-pruebas";
    private const string Audiencia = "comercialnova-api-pruebas";

    // Clave solo para pruebas, generada en cada ejecucion.
    private static readonly SymmetricSecurityKey Clave = new(Encoding.UTF8.GetBytes(Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N")));

    private WebApplicationFactory<Program>? _fabrica;

    public ApiHttpTests(BaseDatosPruebaFixture fixture) : base(fixture)
    {
    }

    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();
        if (!Fixture.Disponible)
        {
            return;
        }

        _fabrica = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:ComercialNova"] = Cadena,
                ["VencimientoReservas:Habilitado"] = "false",
                ["Authentication:Schemes:Bearer:ValidIssuer"] = Emisor,
                ["Authentication:Schemes:Bearer:ValidAudiences:0"] = Audiencia
            }));
            builder.ConfigureServices(services =>
                services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme,
                    o => o.TokenValidationParameters.IssuerSigningKey = Clave));
        });
    }

    public override async Task DisposeAsync()
    {
        if (_fabrica is not null)
        {
            await _fabrica.DisposeAsync();
        }

        await base.DisposeAsync();
    }

    private async Task<HttpClient> ClienteComoAsync(string? correo)
    {
        var cliente = _fabrica!.CreateClient();
        if (correo is not null)
        {
            var usuarioId = await UsuarioIdAsync(correo);
            var token = new JwtSecurityToken(Emisor, Audiencia,
                new[] { new Claim("sub", usuarioId.ToString()) },
                expires: DateTime.UtcNow.AddMinutes(10),
                signingCredentials: new SigningCredentials(Clave, SecurityAlgorithms.HmacSha256));
            cliente.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", new JwtSecurityTokenHandler().WriteToken(token));
        }

        return cliente;
    }

    [SkippableFact]
    public async Task Sin_token_responde_401()
    {
        RequiereBase();
        var respuesta = await (await ClienteComoAsync(null)).GetAsync("/api/productos");
        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [SkippableFact]
    public async Task Health_es_anonimo_y_confirma_conexion()
    {
        RequiereBase();
        var respuesta = await (await ClienteComoAsync(null)).GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
    }

    [SkippableFact]
    public async Task Consulta_productos_clientes_e_inventario()
    {
        RequiereBase();
        var cliente = await ClienteComoAsync(Vendedora);

        foreach (var ruta in new[] { "/api/productos?tamanoPagina=5", "/api/clientes", "/api/bodegas", "/api/inventario?sku=NOVA-LAP-001",
                     "/api/inventario/movimientos?tipo=ENTRADA" })
        {
            var respuesta = await cliente.GetAsync(ruta);
            Assert.True(respuesta.StatusCode == HttpStatusCode.OK, $"{ruta} devolvio {(int)respuesta.StatusCode}");
        }
    }

    [SkippableFact]
    public async Task Cantidad_invalida_responde_400_con_problem_details()
    {
        RequiereBase();
        var cliente = await ClienteComoAsync(Vendedora);

        var respuesta = await cliente.PostAsJsonAsync("/api/pedidos", new
        {
            clienteId = await ClienteIdAsync("DEMO-CLI-001"),
            bodegaId = await BodegaIdAsync("Bodega Principal"),
            lineas = new[] { new { productoId = await ProductoIdAsync("NOVA-MOU-001"), cantidad = 0 } }
        });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Equal("application/problem+json", respuesta.Content.Headers.ContentType?.MediaType);
        using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        Assert.Equal("VALIDACION", json.RootElement.GetProperty("codigo").GetString());
    }

    [SkippableFact]
    public async Task Reserva_sin_stock_responde_409_con_disponible()
    {
        RequiereBase();
        var cliente = await ClienteComoAsync(Vendedora);
        var creado = await cliente.PostAsJsonAsync("/api/pedidos", new
        {
            clienteId = await ClienteIdAsync("DEMO-CLI-001"),
            bodegaId = await BodegaIdAsync("Bodega Principal"),
            lineas = new[] { new { productoId = await ProductoIdAsync("NOVA-LAP-001"), cantidad = 3 } }
        });
        Assert.Equal(HttpStatusCode.Created, creado.StatusCode);
        using var pedido = JsonDocument.Parse(await creado.Content.ReadAsStringAsync());
        var pedidoId = pedido.RootElement.GetProperty("pedidoId").GetInt64();

        var respuesta = await cliente.PostAsync($"/api/pedidos/{pedidoId}/reservar", null);

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
        using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        Assert.Equal("STOCK_INSUFICIENTE", json.RootElement.GetProperty("codigo").GetString());
        Assert.Equal(1, json.RootElement.GetProperty("producto").GetProperty("cantidadDisponible").GetInt32());
        var texto = json.RootElement.GetRawText();
        Assert.DoesNotContain("SELECT", texto);
        Assert.DoesNotContain("Host=", texto);
    }

    [SkippableFact]
    public async Task Roles_restringen_operaciones()
    {
        RequiereBase();
        var pedidoId = await PedidoDemoAsync("DEMO-02");

        // Un bodeguero no registra pedidos ni cobra; un vendedor no entrega.
        var bodeguero = await ClienteComoAsync(Bodeguero);
        var vendedor = await ClienteComoAsync(Vendedor);

        Assert.Equal(HttpStatusCode.Forbidden,
            (await bodeguero.PostAsJsonAsync($"/api/pedidos/{pedidoId}/pagar", new { metodo = "EFECTIVO" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await vendedor.PostAsync($"/api/pedidos/{pedidoId}/entregar", null)).StatusCode);

        // Flujo permitido: vendedor paga, bodeguero entrega.
        var pago = await vendedor.PostAsJsonAsync($"/api/pedidos/{pedidoId}/pagar", new { metodo = "EFECTIVO", referencia = "HTTP" });
        Assert.Equal(HttpStatusCode.OK, pago.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await bodeguero.PostAsync($"/api/pedidos/{pedidoId}/entregar", null)).StatusCode);
        Assert.Equal("ENTREGADO", await EstadoPedidoAsync(pedidoId));
    }

    [SkippableFact]
    public async Task Pedido_inexistente_responde_404()
    {
        RequiereBase();
        var respuesta = await (await ClienteComoAsync(Vendedora)).GetAsync("/api/pedidos/999999");
        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
    }
}
