using ComercialNova.Api.Middleware;
using ComercialNova.Application.DTOs.Catalogo;
using ComercialNova.Application.Exceptions;
using ComercialNova.Application.Validators;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace ComercialNova.Tests.Unit;

public sealed class EdicionProductoTests
{
    private static ActualizarProductoRequest Valida() => new()
    {
        Nombre = "Laptop 14 pulgadas",
        Descripcion = "Equipo",
        Precio = 799.99m,
        Activo = true,
        Version = 1
    };

    private static IReadOnlyDictionary<string, string[]> Errores(ActualizarProductoRequest r) =>
        new ActualizarProductoValidator().Validar(r).Errores;

    [Fact]
    public void Solicitud_valida_no_tiene_errores() => Assert.Empty(Errores(Valida()));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Nombre_vacio_es_invalido(string nombre)
    {
        var r = Valida();
        r.Nombre = nombre;
        Assert.True(Errores(r).ContainsKey(nameof(r.Nombre)));
    }

    [Fact]
    public void Nombre_de_mas_de_200_caracteres_es_invalido()
    {
        var r = Valida();
        r.Nombre = new string('x', ActualizarProductoValidator.NombreMaximo + 1);
        Assert.True(Errores(r).ContainsKey(nameof(r.Nombre)));
    }

    [Theory]
    [InlineData("-0.01")]
    [InlineData("10.555")]
    [InlineData("1000000000000")]
    public void Precio_fuera_de_rango_o_con_mas_de_dos_decimales_es_invalido(string precio)
    {
        var r = Valida();
        r.Precio = decimal.Parse(precio, System.Globalization.CultureInfo.InvariantCulture);
        Assert.True(Errores(r).ContainsKey(nameof(r.Precio)));
    }

    [Fact]
    public void Precio_cero_es_valido()
    {
        var r = Valida();
        r.Precio = 0m;
        Assert.Empty(Errores(r));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Sin_version_es_invalido(int version)
    {
        var r = Valida();
        r.Version = version;
        Assert.True(Errores(r).ContainsKey(nameof(r.Version)));
    }

    [Fact]
    public void Version_desactualizada_responde_409_con_la_version_actual()
    {
        var problema = FabricaProblemas.Crear(new VersionDesactualizadaException("Producto", 7, 3, 4), new DefaultHttpContext());

        Assert.Equal(StatusCodes.Status409Conflict, problema.Status);
        Assert.Equal("VERSION_DESACTUALIZADA", problema.Extensions["codigo"]);
        Assert.Equal(3, problema.Extensions["versionEnviada"]);
        Assert.Equal(4, problema.Extensions["versionActual"]);
    }
}
