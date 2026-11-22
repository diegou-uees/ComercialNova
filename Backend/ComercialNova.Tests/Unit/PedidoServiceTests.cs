using ComercialNova.Application.DTOs.Pedidos;
using ComercialNova.Application.Exceptions;
using ComercialNova.Application.Services;
using ComercialNova.Application.Validators;
using ComercialNova.Domain.Entities;
using ComercialNova.Domain.Enums;
using ComercialNova.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ComercialNova.Tests.Unit;

public sealed class PedidoServiceTests
{
    private readonly ClienteRepositoryFalso _clientes = new();
    private readonly BodegaRepositoryFalso _bodegas = new();
    private readonly ProductoRepositoryFalso _productos = new();
    private readonly PedidoRepositoryFalso _pedidos = new();
    private readonly OperacionesPedidoFalsas _operaciones = new();
    private readonly UsuarioActualFalso _usuario = new();

    public PedidoServiceTests()
    {
        _clientes.Clientes[1] = new Cliente { ClienteId = 1, Activo = true };
        _clientes.Clientes[2] = new Cliente { ClienteId = 2, Activo = false };
        _bodegas.Bodegas[1] = new Bodega { BodegaId = 1, Activa = true };
        _productos.Productos[5] = new Producto { ProductoId = 5, Sku = "NOVA-MOU-001", Activo = true, Precio = 19.50m };
        _productos.Productos[9] = new Producto { ProductoId = 9, Sku = "INACTIVO", Activo = false };
    }

    private PedidoService Crear() => new(_pedidos, _operaciones, _clientes, _bodegas, _productos,
        new FacturaRepositoryFalso(), _usuario, new CrearPedidoValidator(), new PagarPedidoValidator(),
        new PedidoFiltroValidator(), NullLogger<PedidoService>.Instance);

    private static CrearPedidoRequest Solicitud(long cliente = 1, long producto = 5, int cantidad = 2) => new()
    {
        ClienteId = cliente,
        BodegaId = 1,
        Lineas = new() { new LineaPedidoRequest { ProductoId = producto, Cantidad = cantidad } }
    };

    [Fact]
    public async Task Registra_pedido_valido_con_usuario_del_token()
    {
        var pedido = await Crear().CrearAsync(Solicitud(), CancellationToken.None);

        var creado = Assert.Single(_pedidos.Creados);
        Assert.Equal(2L, creado.UsuarioId);
        Assert.Equal("BORRADOR", pedido.Estado);
        Assert.Empty(_operaciones.Llamadas); // registrar no reserva inventario
    }

    [Fact]
    public async Task Rechaza_cantidad_invalida_sin_llegar_al_repositorio()
    {
        await Assert.ThrowsAsync<ValidacionException>(() => Crear().CrearAsync(Solicitud(cantidad: 0), CancellationToken.None));
        Assert.Empty(_pedidos.Creados);
    }

    [Fact]
    public async Task Rechaza_cliente_inactivo()
    {
        var ex = await Assert.ThrowsAsync<ValidacionException>(() => Crear().CrearAsync(Solicitud(cliente: 2), CancellationToken.None));
        Assert.Contains("ClienteId", ex.Errores.Keys);
    }

    [Theory]
    [InlineData(9L)]
    [InlineData(999L)]
    public async Task Rechaza_producto_inactivo_o_inexistente(long productoId)
    {
        var ex = await Assert.ThrowsAsync<ValidacionException>(() =>
            Crear().CrearAsync(Solicitud(producto: productoId), CancellationToken.None));
        Assert.Contains("Lineas[0].ProductoId", ex.Errores.Keys);
    }

    [Fact]
    public async Task Sin_usuario_autenticado_responde_no_autenticado()
    {
        _usuario.UsuarioId = null;
        await Assert.ThrowsAsync<NoAutenticadoException>(() => Crear().CrearAsync(Solicitud(), CancellationToken.None));
    }

    [Theory]
    [InlineData("RESERVADO")]
    [InlineData("FACTURADO")]
    [InlineData("CANCELADO")]
    public async Task Reservar_en_estado_no_permitido_es_conflicto_sin_llamar_funcion(string estado)
    {
        _pedidos.Cabeceras[50] = new Pedido { PedidoId = 50, Estado = estado };
        await Assert.ThrowsAsync<EstadoInvalidoException>(() => Crear().ConfirmarReservaAsync(50, CancellationToken.None));
        Assert.Empty(_operaciones.Llamadas);
    }

    [Fact]
    public async Task Pagar_pedido_en_borrador_es_conflicto()
    {
        _pedidos.Cabeceras[51] = new Pedido { PedidoId = 51, Estado = "BORRADOR" };
        await Assert.ThrowsAsync<EstadoInvalidoException>(() =>
            Crear().ConfirmarPagoAsync(51, new PagarPedidoRequest { Metodo = MetodoPago.Efectivo }, CancellationToken.None));
    }

    [Fact]
    public async Task Pagar_envia_codigo_de_metodo_de_la_base()
    {
        _pedidos.Cabeceras[52] = new Pedido { PedidoId = 52, Estado = "RESERVADO" };
        await Crear().ConfirmarPagoAsync(52, new PagarPedidoRequest { Metodo = MetodoPago.Transferencia }, CancellationToken.None);
        Assert.Contains("pagar:52:TRANSFERENCIA", _operaciones.Llamadas);
    }

    [Fact]
    public async Task Pedido_inexistente_es_no_encontrado()
    {
        await Assert.ThrowsAsync<RecursoNoEncontradoException>(() => Crear().CancelarAsync(404, CancellationToken.None));
    }

    [Fact]
    public async Task Vencimiento_procesa_lotes_hasta_lote_incompleto()
    {
        _operaciones.ResultadosVencimiento.Enqueue(10);
        _operaciones.ResultadosVencimiento.Enqueue(10);
        _operaciones.ResultadosVencimiento.Enqueue(3);
        var servicio = new VencimientoReservasService(_operaciones, NullLogger<VencimientoReservasService>.Instance);

        var total = await servicio.VencerPendientesAsync(10, 5, CancellationToken.None);

        Assert.Equal(23, total);
        Assert.Equal(3, _operaciones.Llamadas.Count);
    }
}
