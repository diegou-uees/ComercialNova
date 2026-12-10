using ComercialNova.Application.DTOs.Catalogo;
using ComercialNova.Application.DTOs.Comunes;
using ComercialNova.Application.DTOs.Facturas;
using ComercialNova.Application.DTOs.Pedidos;
using ComercialNova.Application.DTOs.Seguridad;
using ComercialNova.Application.Interfaces;
using ComercialNova.Domain.Entities;

namespace ComercialNova.Tests.Fakes;

// Dobles de prueba en memoria, sin bibliotecas de mocking.

/// <summary>Hash de prueba: "hash:" + clave. Acepta además la clave "correcta" para cualquier usuario sembrado.</summary>
public sealed class HashClavesFalso : IHashClaves
{
    public const string ClaveSembrada = "correcta";
    public string Calcular(CredencialUsuario usuario, string clave) => "hash:" + clave;
    public bool Verificar(CredencialUsuario usuario, string clave) =>
        usuario.ClaveHash == "hash:" + clave || (clave == ClaveSembrada && !usuario.ClaveHash.StartsWith("hash:"));
}

public sealed class EmisorTokenFalso : IEmisorToken
{
    public (string Token, DateTime ExpiraEn) Emitir(CredencialUsuario usuario) =>
        ("token-de-" + usuario.UsuarioId, new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc));
}

public sealed class UsuarioActualFalso : IUsuarioActual
{
    public long? UsuarioId { get; set; } = 2;
    public string? Rol { get; set; } = "VENDEDOR";
}

public sealed class ClienteRepositoryFalso : IClienteRepository
{
    public Dictionary<long, Cliente> Clientes { get; } = new();

    public Task<ResultadoPaginado<ClienteDto>> ListarAsync(ClienteFiltro filtro, CancellationToken ct) =>
        throw new NotSupportedException();

    public Task<Cliente?> ObtenerAsync(long clienteId, CancellationToken ct) =>
        Task.FromResult(Clientes.GetValueOrDefault(clienteId));
}

public sealed class BodegaRepositoryFalso : IBodegaRepository
{
    public Dictionary<long, Bodega> Bodegas { get; } = new();

    public Task<IReadOnlyList<Bodega>> ListarAsync(bool? activa, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Bodega>>(Bodegas.Values.ToList());

    public Task<Bodega?> ObtenerAsync(long bodegaId, CancellationToken ct) =>
        Task.FromResult(Bodegas.GetValueOrDefault(bodegaId));
}

public sealed class ProductoRepositoryFalso : IProductoRepository
{
    public Dictionary<long, Producto> Productos { get; } = new();

    public Task<ResultadoPaginado<ProductoDto>> ListarAsync(ProductoFiltro filtro, CancellationToken ct) =>
        throw new NotSupportedException();

    public Task<ProductoDto?> ObtenerAsync(long productoId, CancellationToken ct) => throw new NotSupportedException();

    public Task ActualizarAsync(long productoId, ActualizarProductoRequest datos, long usuarioId, CancellationToken ct) =>
        throw new NotSupportedException();

    public Task<IReadOnlyList<Producto>> ObtenerPorIdsAsync(IReadOnlyCollection<long> productoIds, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Producto>>(productoIds.Where(Productos.ContainsKey).Select(id => Productos[id]).ToList());
}

public sealed class PedidoRepositoryFalso : IPedidoRepository
{
    public List<NuevoPedido> Creados { get; } = new();
    public Dictionary<long, Pedido> Cabeceras { get; } = new();

    public Task<long> CrearAsync(NuevoPedido pedido, CancellationToken ct)
    {
        Creados.Add(pedido);
        var id = 100 + Creados.Count;
        Cabeceras[id] = new Pedido { PedidoId = id, Estado = "BORRADOR", ClienteId = pedido.ClienteId, BodegaId = pedido.BodegaId };
        return Task.FromResult((long)id);
    }

    public Task<Pedido?> ObtenerCabeceraAsync(long pedidoId, CancellationToken ct) =>
        Task.FromResult(Cabeceras.GetValueOrDefault(pedidoId));

    public Task<PedidoDto?> ObtenerAsync(long pedidoId, CancellationToken ct) =>
        Task.FromResult(Cabeceras.TryGetValue(pedidoId, out var p)
            ? new PedidoDto { PedidoId = p.PedidoId, Estado = p.Estado }
            : null);

    public Task<ResultadoPaginado<PedidoResumenDto>> ListarAsync(PedidoFiltro filtro, CancellationToken ct) =>
        throw new NotSupportedException();
}

public sealed class OperacionesPedidoFalsas : IOperacionesPedidoRepository
{
    public List<string> Llamadas { get; } = new();
    public Queue<int> ResultadosVencimiento { get; } = new();

    public Task ConfirmarReservaAsync(long pedidoId, long usuarioId, CancellationToken ct)
    {
        Llamadas.Add($"reservar:{pedidoId}");
        return Task.CompletedTask;
    }

    public Task<long> ConfirmarPagoAsync(long pedidoId, string metodo, string? referencia, long usuarioId, CancellationToken ct)
    {
        Llamadas.Add($"pagar:{pedidoId}:{metodo}");
        return Task.FromResult(1L);
    }

    public Task EntregarAsync(long pedidoId, long usuarioId, CancellationToken ct)
    {
        Llamadas.Add($"entregar:{pedidoId}:{usuarioId}");
        return Task.CompletedTask;
    }

    public Task CancelarAsync(long pedidoId, long usuarioId, CancellationToken ct)
    {
        Llamadas.Add($"cancelar:{pedidoId}");
        return Task.CompletedTask;
    }

    public Task<int> VencerReservasAsync(int limite, CancellationToken ct)
    {
        Llamadas.Add($"vencer:{limite}");
        return Task.FromResult(ResultadosVencimiento.Count > 0 ? ResultadosVencimiento.Dequeue() : 0);
    }
}

public sealed class FacturaRepositoryFalso : IFacturaRepository
{
    public Task<FacturaDto?> ObtenerAsync(long facturaId, CancellationToken ct) =>
        Task.FromResult<FacturaDto?>(new FacturaDto { FacturaId = facturaId });

    public Task<FacturaDto?> ObtenerPorPedidoAsync(long pedidoId, CancellationToken ct) =>
        Task.FromResult<FacturaDto?>(null);
}

public sealed class UsuarioRepositoryFalso : IUsuarioRepository
{
    public Task<UsuarioAutenticado?> ObtenerActivoAsync(long usuarioId, CancellationToken ct) =>
        Task.FromResult<UsuarioAutenticado?>(null);
}
