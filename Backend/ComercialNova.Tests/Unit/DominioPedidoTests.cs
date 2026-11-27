using ComercialNova.Domain.Entities;
using ComercialNova.Domain.Enums;
using Xunit;

namespace ComercialNova.Tests.Unit;

public sealed class DominioPedidoTests
{
    [Theory]
    [InlineData("BORRADOR", true, false, false, true)]
    [InlineData("RESERVADO", false, true, false, true)]
    [InlineData("RESERVA_VENCIDA", true, false, false, true)]
    [InlineData("FACTURADO", false, false, true, false)]
    [InlineData("ENTREGADO", false, false, false, false)]
    [InlineData("CANCELADO", false, false, false, false)]
    public void Transiciones_replican_precondiciones_de_las_funciones(string estado, bool reservar, bool pagar, bool entregar, bool cancelar)
    {
        var pedido = new Pedido { Estado = estado };

        Assert.Equal(reservar, pedido.PermiteReservar());
        Assert.Equal(pagar, pedido.PermitePagar());
        Assert.Equal(entregar, pedido.PermiteEntregar());
        Assert.Equal(cancelar, pedido.PermiteCancelar());
    }

    [Fact]
    public void Codigos_coinciden_con_check_de_la_base()
    {
        Assert.Equal("RESERVA_VENCIDA", EstadoPedido.ReservaVencida.ACodigo());
        Assert.Equal("AJUSTE_POS", TipoMovimiento.AjustePositivo.ACodigo());
        Assert.Equal("EFECTIVO", MetodoPago.Efectivo.ACodigo());
    }
}
