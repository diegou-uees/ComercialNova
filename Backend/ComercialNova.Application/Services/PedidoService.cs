using ComercialNova.Application.DTOs.Comunes;
using ComercialNova.Application.DTOs.Facturas;
using ComercialNova.Application.DTOs.Pedidos;
using ComercialNova.Application.Exceptions;
using ComercialNova.Application.Interfaces;
using ComercialNova.Application.Validators;
using ComercialNova.Domain.Entities;
using ComercialNova.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace ComercialNova.Application.Services;

/// <summary>
/// Casos de uso del pedido. Las validaciones previas sirven para devolver mensajes claros;
/// la decision final sobre stock y estados la toman las funciones PostgreSQL bajo bloqueo.
/// </summary>
public sealed class PedidoService : IPedidoService
{
    private readonly IPedidoRepository _pedidos;
    private readonly IOperacionesPedidoRepository _operaciones;
    private readonly IClienteRepository _clientes;
    private readonly IBodegaRepository _bodegas;
    private readonly IProductoRepository _productos;
    private readonly IFacturaRepository _facturas;
    private readonly IUsuarioActual _usuario;
    private readonly IValidador<CrearPedidoRequest> _validadorCrear;
    private readonly IValidador<PagarPedidoRequest> _validadorPago;
    private readonly IValidador<PedidoFiltro> _validadorFiltro;
    private readonly ILogger<PedidoService> _logger;

    public PedidoService(
        IPedidoRepository pedidos,
        IOperacionesPedidoRepository operaciones,
        IClienteRepository clientes,
        IBodegaRepository bodegas,
        IProductoRepository productos,
        IFacturaRepository facturas,
        IUsuarioActual usuario,
        IValidador<CrearPedidoRequest> validadorCrear,
        IValidador<PagarPedidoRequest> validadorPago,
        IValidador<PedidoFiltro> validadorFiltro,
        ILogger<PedidoService> logger)
    {
        _pedidos = pedidos;
        _operaciones = operaciones;
        _clientes = clientes;
        _bodegas = bodegas;
        _productos = productos;
        _facturas = facturas;
        _usuario = usuario;
        _validadorCrear = validadorCrear;
        _validadorPago = validadorPago;
        _validadorFiltro = validadorFiltro;
        _logger = logger;
    }

    public async Task<PedidoDto> CrearAsync(CrearPedidoRequest solicitud, CancellationToken ct)
    {
        _validadorCrear.ValidarOLanzar(solicitud);
        var usuarioId = _usuario.UsuarioIdRequerido();

        var errores = new ResultadoValidacion();

        var cliente = await _clientes.ObtenerAsync(solicitud.ClienteId, ct);
        if (cliente is null)
        {
            errores.Agregar(nameof(solicitud.ClienteId), $"El cliente {solicitud.ClienteId} no existe.");
        }
        else if (!cliente.Activo)
        {
            errores.Agregar(nameof(solicitud.ClienteId), $"El cliente {solicitud.ClienteId} esta inactivo.");
        }

        var bodega = await _bodegas.ObtenerAsync(solicitud.BodegaId, ct);
        if (bodega is null)
        {
            errores.Agregar(nameof(solicitud.BodegaId), $"La bodega {solicitud.BodegaId} no existe.");
        }
        else if (!bodega.Activa)
        {
            errores.Agregar(nameof(solicitud.BodegaId), $"La bodega {solicitud.BodegaId} esta inactiva.");
        }

        var ids = solicitud.Lineas.Select(l => l.ProductoId).Distinct().ToArray();
        var productos = (await _productos.ObtenerPorIdsAsync(ids, ct)).ToDictionary(p => p.ProductoId);
        for (var i = 0; i < solicitud.Lineas.Count; i++)
        {
            var productoId = solicitud.Lineas[i].ProductoId;
            if (!productos.TryGetValue(productoId, out var producto))
            {
                errores.Agregar($"Lineas[{i}].ProductoId", $"El producto {productoId} no existe.");
            }
            else if (!producto.Activo)
            {
                errores.Agregar($"Lineas[{i}].ProductoId", $"El producto {producto.Sku} esta inactivo.");
            }
        }

        errores.LanzarSiInvalido();

        var nuevo = new NuevoPedido(
            solicitud.ClienteId,
            solicitud.BodegaId,
            usuarioId,
            string.IsNullOrWhiteSpace(solicitud.Observaciones) ? null : solicitud.Observaciones.Trim(),
            solicitud.Lineas.Select(l => new LineaNuevoPedido(l.ProductoId, l.Cantidad)).ToList());

        var pedidoId = await _pedidos.CrearAsync(nuevo, ct);
        _logger.LogInformation("Pedido {PedidoId} registrado en BORRADOR por usuario {UsuarioId} con {Lineas} lineas",
            pedidoId, usuarioId, nuevo.Lineas.Count);

        return await ObtenerAsync(pedidoId, ct);
    }

    public Task<ResultadoPaginado<PedidoResumenDto>> ListarAsync(PedidoFiltro filtro, CancellationToken ct)
    {
        _validadorFiltro.ValidarOLanzar(filtro);
        return _pedidos.ListarAsync(filtro, ct);
    }

    public async Task<PedidoDto> ObtenerAsync(long pedidoId, CancellationToken ct) =>
        await _pedidos.ObtenerAsync(pedidoId, ct) ?? throw new RecursoNoEncontradoException("Pedido", pedidoId);

    public async Task<PedidoDto> ConfirmarReservaAsync(long pedidoId, CancellationToken ct)
    {
        var usuarioId = _usuario.UsuarioIdRequerido();
        var pedido = await ObtenerCabeceraAsync(pedidoId, ct);
        if (!pedido.PermiteReservar())
        {
            throw new EstadoInvalidoException(
                $"El pedido {pedidoId} esta en estado {pedido.Estado}; solo se reserva desde BORRADOR o RESERVA_VENCIDA.");
        }

        await _operaciones.ConfirmarReservaAsync(pedidoId, usuarioId, ct);
        _logger.LogInformation("Reserva confirmada para pedido {PedidoId} por usuario {UsuarioId}", pedidoId, usuarioId);
        return await ObtenerAsync(pedidoId, ct);
    }

    public async Task<FacturaDto> ConfirmarPagoAsync(long pedidoId, PagarPedidoRequest solicitud, CancellationToken ct)
    {
        _validadorPago.ValidarOLanzar(solicitud);
        var usuarioId = _usuario.UsuarioIdRequerido();
        var pedido = await ObtenerCabeceraAsync(pedidoId, ct);
        if (!pedido.PermitePagar())
        {
            throw new EstadoInvalidoException(
                $"El pedido {pedidoId} esta en estado {pedido.Estado}; solo se paga un pedido RESERVADO con reserva vigente.");
        }

        var referencia = string.IsNullOrWhiteSpace(solicitud.Referencia) ? null : solicitud.Referencia.Trim();
        var facturaId = await _operaciones.ConfirmarPagoAsync(pedidoId, solicitud.Metodo!.Value.ACodigo(), referencia, usuarioId, ct);
        _logger.LogInformation("Pago simulado confirmado para pedido {PedidoId}; factura interna {FacturaId}", pedidoId, facturaId);

        return await _facturas.ObtenerAsync(facturaId, ct)
               ?? throw new IntegridadDatosException($"La factura {facturaId} del pedido {pedidoId} no se encontro tras el pago.");
    }

    public async Task<PedidoDto> EntregarAsync(long pedidoId, CancellationToken ct)
    {
        var usuarioId = _usuario.UsuarioIdRequerido();
        var pedido = await ObtenerCabeceraAsync(pedidoId, ct);
        if (!pedido.PermiteEntregar())
        {
            throw new EstadoInvalidoException(
                $"El pedido {pedidoId} esta en estado {pedido.Estado}; solo se entrega un pedido FACTURADO.");
        }

        await _operaciones.EntregarAsync(pedidoId, usuarioId, ct);
        _logger.LogInformation("Pedido {PedidoId} entregado por usuario {UsuarioId}", pedidoId, usuarioId);
        return await ObtenerAsync(pedidoId, ct);
    }

    public async Task<PedidoDto> CancelarAsync(long pedidoId, CancellationToken ct)
    {
        var usuarioId = _usuario.UsuarioIdRequerido();
        var pedido = await ObtenerCabeceraAsync(pedidoId, ct);
        if (!pedido.PermiteCancelar())
        {
            throw new EstadoInvalidoException(
                $"El pedido {pedidoId} esta en estado {pedido.Estado}; solo se cancelan pedidos no pagados.");
        }

        await _operaciones.CancelarAsync(pedidoId, usuarioId, ct);
        _logger.LogInformation("Pedido {PedidoId} cancelado por usuario {UsuarioId}", pedidoId, usuarioId);
        return await ObtenerAsync(pedidoId, ct);
    }

    private async Task<Pedido> ObtenerCabeceraAsync(long pedidoId, CancellationToken ct) =>
        await _pedidos.ObtenerCabeceraAsync(pedidoId, ct) ?? throw new RecursoNoEncontradoException("Pedido", pedidoId);
}
