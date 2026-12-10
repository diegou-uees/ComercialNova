
using System.Text.Json.Serialization;
using ComercialNova.Api.BackgroundServices;
using ComercialNova.Api.Configuration;
using ComercialNova.Api.Middleware;
using ComercialNova.Application;
using ComercialNova.Application.Exceptions;
using ComercialNova.Infrastructure;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(
        new JsonStringEnumConverter(
            new UpperSnakeCaseNamingPolicy(),
            allowIntegerValues: false)));

// Configuración de errores de validación.
builder.Services.Configure<ApiBehaviorOptions>(o =>
    o.InvalidModelStateResponseFactory = contexto =>
{
    var errores = contexto.ModelState
        .Where(e => e.Value?.Errors.Count > 0)
        .ToDictionary(
            e => e.Key,
            e => e.Value!.Errors.Select(x =>
                string.IsNullOrWhiteSpace(x.ErrorMessage)
                    ? "Valor no valido."
                    : x.ErrorMessage).ToArray());

    var problema = FabricaProblemas.Crear(
        new ValidacionException(errores),
        contexto.HttpContext);

    return new BadRequestObjectResult(problema)
    {
        ContentTypes = { "application/problem+json" }
    };
});

// Registro de servicios.
builder.Services.AddProblemDetails();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddSeguridadComercialNova(builder.Configuration);
builder.Services.AddScoped<Microsoft.AspNetCore.Identity.IPasswordHasher<ComercialNova.Application.Interfaces.CredencialUsuario>, Microsoft.AspNetCore.Identity.PasswordHasher<ComercialNova.Application.Interfaces.CredencialUsuario>>();
builder.Services.AddScoped<ComercialNova.Application.Interfaces.IHashClaves, ComercialNova.Api.Configuration.HashClavesIdentity>();
builder.Services.AddSwaggerComercialNova();
builder.Services.AddVencimientoReservas(builder.Configuration);

builder.Services.AddHealthChecks()
    .AddCheck<HealthCheckPostgres>("postgresql");

// Configuración CORS para Angular.
builder.Services.AddCors(options =>
{
    options.AddPolicy("AngularFrontend", policy =>
    {
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// Construcción de la aplicación.
var app = builder.Build();

// Middleware de manejo de errores.
app.UseMiddleware<ManejoErroresMiddleware>();
app.UseStatusCodePages();

// Swagger.
if (app.Environment.IsDevelopment() ||
    app.Configuration.GetValue<bool>("Swagger:Habilitado"))
{
    app.UseSwagger();
    app.UseSwaggerUI(o =>
        o.DocumentTitle = "Comercial Nova API");
}

// Enrutamiento.
app.UseRouting();

// Habilitar CORS antes de la autenticación.
app.UseCors("AngularFrontend");

// Seguridad.
app.UseAuthentication();
app.UseAuthorization();

// Endpoints.
app.MapControllers();
app.MapHealthChecks("/health").AllowAnonymous();

app.Run();

/// <summary>
/// Punto de entrada expuesto para WebApplicationFactory
/// en las pruebas.
/// </summary>
public partial class Program
{
}
