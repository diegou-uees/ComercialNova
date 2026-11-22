using ComercialNova.Application.Exceptions;
using ComercialNova.Infrastructure.Data;
using Npgsql;
using Xunit;

namespace ComercialNova.Tests.Unit;

/// <summary>Los mensajes son los textos exactos de los RAISE EXCEPTION de Comercial_Nova_PostgreSQL.sql.</summary>
public sealed class TraductorErroresPostgresTests
{
    private static PostgresException Error(string sqlState, string mensaje) => new(mensaje, "ERROR", "ERROR", sqlState);

    [Fact]
    public void Stock_insuficiente_extrae_producto_y_bodega()
    {
        Assert.True(TraductorErroresPostgres.IntentarTraducir(Error("P0001", "STOCK_INSUFICIENTE producto 1, bodega 2"), out var ex));
        var stock = Assert.IsType<StockInsuficienteException>(ex);
        Assert.Equal(1L, stock.ProductoId);
        Assert.Equal(2L, stock.BodegaId);
    }

    [Theory]
    [InlineData("Pedido inexistente o estado no permite reservar", "ESTADO_INVALIDO")]
    [InlineData("Pedido sin productos", "PEDIDO_SIN_PRODUCTOS")]
    [InlineData("Existen reservas activas", "RESERVA_ACTIVA_EXISTENTE")]
    [InlineData("Pedido no esta reservado", "ESTADO_INVALIDO")]
    [InlineData("Reserva incompleta o vencida: no cobrar", "RESERVA_NO_VIGENTE")]
    [InlineData("Pedido no esta facturado", "ESTADO_INVALIDO")]
    [InlineData("Sin reserva activa", "SIN_RESERVA_ACTIVA")]
    [InlineData("No se puede cancelar pedido pagado", "ESTADO_INVALIDO")]
    public void Mensajes_de_negocio_son_conflictos(string mensaje, string codigo)
    {
        Assert.True(TraductorErroresPostgres.IntentarTraducir(Error("P0001", mensaje), out var ex));
        Assert.IsAssignableFrom<ConflictoException>(ex);
        Assert.Equal(codigo, ex!.Codigo);
    }

    [Theory]
    [InlineData("Inconsistencia de inventario producto 3")]
    [InlineData("Reserva inconsistente")]
    [InlineData("Configurar RESERVA_MINUTOS")]
    public void Errores_de_integridad_o_configuracion_no_son_conflictos(string mensaje)
    {
        Assert.True(TraductorErroresPostgres.IntentarTraducir(Error("P0001", mensaje), out var ex));
        Assert.False(ex is ConflictoException);
    }

    [Theory]
    [InlineData("40001")]
    [InlineData("40P01")]
    [InlineData("55P03")]
    public void Bloqueos_y_serializacion_son_concurrencia(string sqlState)
    {
        Assert.True(TraductorErroresPostgres.IntentarTraducir(Error(sqlState, "x"), out var ex));
        Assert.IsType<ConcurrenciaException>(ex);
    }

    [Theory]
    [InlineData("P0001", "Mensaje no previsto")]
    [InlineData("42P01", "relation does not exist")]
    [InlineData("42883", "function does not exist")]
    public void Errores_desconocidos_no_se_traducen(string sqlState, string mensaje)
    {
        Assert.False(TraductorErroresPostgres.IntentarTraducir(Error(sqlState, mensaje), out _));
    }

    [Fact]
    public void Reservar_de_nuevo_un_pedido_vencido_tiene_mensaje_especifico()
    {
        var error = new PostgresException("duplicate key value violates unique constraint", "ERROR", "ERROR", "23505",
            constraintName: TraductorErroresPostgres.RestriccionReservaPorDetalle);

        Assert.True(TraductorErroresPostgres.IntentarTraducir(error, out var ex));
        Assert.Equal("RESERVA_NO_RENOVABLE", ex!.Codigo);
    }

    [Fact]
    public void Violacion_check_es_dato_invalido()
    {
        Assert.True(TraductorErroresPostgres.IntentarTraducir(Error("23514", "check"), out var ex));
        Assert.IsType<ValidacionException>(ex);
    }
}
