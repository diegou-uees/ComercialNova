using ComercialNova.Api.Middleware;
using ComercialNova.Application.Exceptions;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace ComercialNova.Tests.Unit;

public sealed class FabricaProblemasTests
{
    private static int? Status(Exception ex) => FabricaProblemas.Crear(ex, new DefaultHttpContext()).Status;

    [Fact]
    public void Mapea_codigos_http()
    {
        Assert.Equal(400, Status(new ValidacionException("Campo", "error")));
        Assert.Equal(404, Status(new RecursoNoEncontradoException("Pedido", 1)));
        Assert.Equal(409, Status(new StockInsuficienteException(1, 1)));
        Assert.Equal(409, Status(new ConcurrenciaException("x")));
        Assert.Equal(409, Status(new EstadoInvalidoException("x")));
        Assert.Equal(503, Status(new ServicioNoDisponibleException()));
        Assert.Equal(500, Status(new IntegridadDatosException("detalle tecnico")));
        Assert.Equal(500, Status(new InvalidOperationException("Host=db;Password=secreto")));
    }

    [Fact]
    public void Error_interno_no_expone_detalles()
    {
        var problema = FabricaProblemas.Crear(new InvalidOperationException("Host=db;Password=secreto SELECT * FROM nova.usuario"),
            new DefaultHttpContext());

        Assert.Equal(FabricaProblemas.MensajeInterno, problema.Detail);
        Assert.Equal("ERROR_INTERNO", problema.Extensions["codigo"]);
    }

    [Fact]
    public void Stock_insuficiente_incluye_producto_y_disponible()
    {
        var problema = FabricaProblemas.Crear(
            new StockInsuficienteException(1, 1, "NOVA-LAP-001", "Laptop", 2, 1), new DefaultHttpContext());

        Assert.Equal("STOCK_INSUFICIENTE", problema.Extensions["codigo"]);
        Assert.True(problema.Extensions.ContainsKey("producto"));
        Assert.Contains("disponible 1", problema.Detail);
    }
}
