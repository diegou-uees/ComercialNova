using Microsoft.OpenApi.Models;

namespace ComercialNova.Api.Configuration;

public static class SwaggerExtensions
{
    public static IServiceCollection AddSwaggerComercialNova(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(opciones =>
        {
            opciones.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Comercial Nova API",
                Version = "v1",
                Description = "Prototipo academico N-Tier. Pagos simulados; facturas internas, no comprobantes SRI."
            });

            foreach (var archivo in new[] { "ComercialNova.Api.xml", "ComercialNova.Application.xml" })
            {
                var ruta = Path.Combine(AppContext.BaseDirectory, archivo);
                if (File.Exists(ruta))
                {
                    opciones.IncludeXmlComments(ruta);
                }
            }

            var esquema = new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "Token JWT. En desarrollo: dotnet user-jwts create --name <usuario_id>",
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            };
            opciones.AddSecurityDefinition("Bearer", esquema);
            opciones.AddSecurityRequirement(new OpenApiSecurityRequirement { [esquema] = Array.Empty<string>() });
        });
        return services;
    }
}
