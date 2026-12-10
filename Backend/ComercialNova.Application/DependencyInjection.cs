using ComercialNova.Application.DTOs.Inventario;
using ComercialNova.Application.DTOs.Pedidos;
using ComercialNova.Application.Interfaces;
using ComercialNova.Application.Services;
using ComercialNova.Application.Validators;
using Microsoft.Extensions.DependencyInjection;

namespace ComercialNova.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton<IValidador<CrearPedidoRequest>, CrearPedidoValidator>();
        services.AddSingleton<IValidador<PagarPedidoRequest>, PagarPedidoValidator>();
        services.AddSingleton<IValidador<PedidoFiltro>, PedidoFiltroValidator>();
        services.AddSingleton<IValidador<MovimientoFiltro>, MovimientoFiltroValidator>();

        services.AddScoped<ICatalogoService, CatalogoService>();
        services.AddScoped<IInventarioService, InventarioService>();
        services.AddScoped<IPedidoService, PedidoService>();
        services.AddScoped<IFacturaService, FacturaService>();
        services.AddScoped<IVencimientoReservasService, VencimientoReservasService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IAdministracionService, AdministracionService>();
        services.AddScoped<IMovimientoManualService, MovimientoManualService>();
        services.AddScoped<IReservaService, ReservaService>();
        return services;
    }
}
