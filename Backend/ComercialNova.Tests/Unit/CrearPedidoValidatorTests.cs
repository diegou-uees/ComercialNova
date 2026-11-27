using ComercialNova.Application.DTOs.Pedidos;
using ComercialNova.Application.Validators;
using Xunit;

namespace ComercialNova.Tests.Unit;

public sealed class CrearPedidoValidatorTests
{
    private readonly CrearPedidoValidator _validador = new();

    private static CrearPedidoRequest Valido() => new()
    {
        ClienteId = 1,
        BodegaId = 1,
        Lineas = new() { new LineaPedidoRequest { ProductoId = 5, Cantidad = 2 } }
    };

    [Fact]
    public void Pedido_valido_no_tiene_errores()
    {
        Assert.True(_validador.Validar(Valido()).EsValido);
    }

    // Escenario 2: rechazar cantidades invalidas.
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(CrearPedidoValidator.CantidadMaximaPorLinea + 1)]
    public void Rechaza_cantidades_invalidas(int cantidad)
    {
        var solicitud = Valido();
        solicitud.Lineas[0].Cantidad = cantidad;

        var resultado = _validador.Validar(solicitud);

        Assert.False(resultado.EsValido);
        Assert.Contains("Lineas[0].Cantidad", resultado.Errores.Keys);
    }

    [Fact]
    public void Rechaza_pedido_sin_lineas()
    {
        var solicitud = Valido();
        solicitud.Lineas.Clear();

        Assert.Contains("Lineas", _validador.Validar(solicitud).Errores.Keys);
    }

    [Fact]
    public void Rechaza_producto_repetido_por_restriccion_unique_del_detalle()
    {
        var solicitud = Valido();
        solicitud.Lineas.Add(new LineaPedidoRequest { ProductoId = 5, Cantidad = 1 });

        var resultado = _validador.Validar(solicitud);

        Assert.False(resultado.EsValido);
        Assert.Contains("Repetidos: 5", resultado.Errores["Lineas"][0]);
    }
}
