using ComercialNova.Application.DTOs.Catalogo;
using ComercialNova.Application.Exceptions;
using ComercialNova.Application.Interfaces;
using Xunit;
using Xunit.Abstractions;

namespace ComercialNova.Tests.Integration;

/// <summary>
/// Problema 2 del caso: dos empleados modifican a la vez el mismo producto. Con control optimista por
/// <c>producto.version</c>, el primero que guarda gana y el segundo recibe VERSION_DESACTUALIZADA en vez de
/// pisar los cambios sin saberlo.
/// </summary>
[Collection(ColeccionBaseDatos.Nombre)]
public sealed class ConcurrenciaProductoTests : PruebaIntegracionBase
{
    private const string Sku = "NOVA-LAP-001";
    private const string Administrador = "admin@comercialnova.example";

    private readonly ITestOutputHelper _salida;

    public ConcurrenciaProductoTests(BaseDatosPruebaFixture fixture, ITestOutputHelper salida) : base(fixture) => _salida = salida;

    private static ActualizarProductoRequest Cambio(ProductoDto leido, string nombre, decimal precio) => new()
    {
        Nombre = nombre,
        Descripcion = leido.Descripcion,
        Precio = precio,
        Activo = leido.Activo,
        Version = leido.Version
    };

    [SkippableFact]
    public async Task Guardar_con_la_version_leida_actualiza_e_incrementa_la_version()
    {
        RequiereBase();
        var productoId = await ProductoIdAsync(Sku);
        var (scope, servicio) = await ServicioComoAsync<ICatalogoService>(Bodeguero);
        await using var _ = scope;

        var leido = await servicio.ObtenerProductoAsync(productoId, CancellationToken.None);
        var guardado = await servicio.ActualizarProductoAsync(productoId, Cambio(leido, "  Laptop editada  ", 750.50m), CancellationToken.None);

        Assert.Equal(leido.Version + 1, guardado.Version);
        Assert.Equal("Laptop editada", guardado.Nombre);
        Assert.Equal(750.50m, guardado.Precio);
        Assert.Equal(1L, await ConsultarAsync<long>("""
            SELECT count(*) FROM nova.auditoria
            WHERE entidad = 'PRODUCTO' AND registro_id = @productoId AND accion = 'MODIFICAR'
            """, new { productoId }));
    }

    /// <summary>Dos empleados abren el mismo producto (misma version) y guardan uno despues del otro.</summary>
    [SkippableFact]
    public async Task El_segundo_que_guarda_con_una_version_vieja_recibe_conflicto_y_no_pisa_al_primero()
    {
        RequiereBase();
        var productoId = await ProductoIdAsync(Sku);
        var (scopeA, servicioA) = await ServicioComoAsync<ICatalogoService>(Administrador);
        var (scopeB, servicioB) = await ServicioComoAsync<ICatalogoService>(Bodeguero);
        await using var _a = scopeA;
        await using var _b = scopeB;

        var leidoA = await servicioA.ObtenerProductoAsync(productoId, CancellationToken.None);
        var leidoB = await servicioB.ObtenerProductoAsync(productoId, CancellationToken.None);
        Assert.Equal(leidoA.Version, leidoB.Version);

        _salida.WriteLine($"Administrador y bodeguero abren {Sku} en la versión {leidoA.Version}.");
        var guardadoA = await servicioA.ActualizarProductoAsync(productoId, Cambio(leidoA, "Cambio de A", 700m), CancellationToken.None);
        _salida.WriteLine($"Administrador guarda precio 700: OK, versión {guardadoA.Version}.");
        var error = await Assert.ThrowsAsync<VersionDesactualizadaException>(() =>
            servicioB.ActualizarProductoAsync(productoId, Cambio(leidoB, "Cambio de B", 900m), CancellationToken.None));

        _salida.WriteLine($"Bodeguero guarda precio 900 con la versión {leidoB.Version}: rechazado, {error.Codigo} (actual {error.VersionActual}).");
        Assert.Equal(leidoB.Version, error.VersionEnviada);
        Assert.Equal(leidoA.Version + 1, error.VersionActual);
        var final = await servicioA.ObtenerProductoAsync(productoId, CancellationToken.None);
        Assert.Equal("Cambio de A", final.Nombre);
        Assert.Equal(700m, final.Precio);
        Assert.Equal(leidoA.Version + 1, final.Version);
    }

    /// <summary>Los dos guardan en el mismo instante, con conexiones distintas: exactamente uno lo logra.</summary>
    [SkippableFact]
    public async Task Dos_guardados_simultaneos_aplican_uno_solo()
    {
        RequiereBase();
        var productoId = await ProductoIdAsync(Sku);
        var (scopeA, servicioA) = await ServicioComoAsync<ICatalogoService>(Administrador);
        var (scopeB, servicioB) = await ServicioComoAsync<ICatalogoService>(Bodeguero);
        await using var _a = scopeA;
        await using var _b = scopeB;
        var leido = await servicioA.ObtenerProductoAsync(productoId, CancellationToken.None);

        var salida = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task<Exception?> Intentar(ICatalogoService servicio, string nombre)
        {
            await salida.Task;
            try
            {
                await servicio.ActualizarProductoAsync(productoId, Cambio(leido, nombre, leido.Precio), CancellationToken.None);
                return null;
            }
            catch (Exception ex)
            {
                return ex;
            }
        }

        var tareas = new[] { Task.Run(() => Intentar(servicioA, "Guardado A")), Task.Run(() => Intentar(servicioB, "Guardado B")) };
        salida.SetResult();
        var resultados = await Task.WhenAll(tareas);

        _salida.WriteLine($"Guardado simultáneo A: {(resultados[0] is null ? "OK" : ((AplicacionException)resultados[0]!).Codigo)}");
        _salida.WriteLine($"Guardado simultáneo B: {(resultados[1] is null ? "OK" : ((AplicacionException)resultados[1]!).Codigo)}");
        Assert.Single(resultados, r => r is null);
        Assert.IsType<VersionDesactualizadaException>(Assert.Single(resultados, r => r is not null));
        var final = await servicioA.ObtenerProductoAsync(productoId, CancellationToken.None);
        Assert.Equal(leido.Version + 1, final.Version);
        Assert.Contains(final.Nombre, new[] { "Guardado A", "Guardado B" });
    }

    [SkippableFact]
    public async Task Producto_inexistente_responde_no_encontrado()
    {
        RequiereBase();
        var (scope, servicio) = await ServicioComoAsync<ICatalogoService>(Bodeguero);
        await using var _ = scope;

        await Assert.ThrowsAsync<RecursoNoEncontradoException>(() => servicio.ActualizarProductoAsync(999_999,
            new ActualizarProductoRequest { Nombre = "X", Precio = 1m, Activo = true, Version = 1 }, CancellationToken.None));
    }
}
