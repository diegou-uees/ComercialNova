using ComercialNova.Application.DTOs.Catalogo;
using ComercialNova.Application.DTOs.Comunes;
using ComercialNova.Application.Exceptions;
using ComercialNova.Application.Interfaces;
using ComercialNova.Application.Validators;
using ComercialNova.Domain.Entities;

namespace ComercialNova.Application.Services;

public sealed class CatalogoService : ICatalogoService
{
    private readonly IProductoRepository _productos;
    private readonly IClienteRepository _clientes;
    private readonly IBodegaRepository _bodegas;

    public CatalogoService(IProductoRepository productos, IClienteRepository clientes, IBodegaRepository bodegas)
    {
        _productos = productos;
        _clientes = clientes;
        _bodegas = bodegas;
    }

    public Task<ResultadoPaginado<ProductoDto>> ListarProductosAsync(ProductoFiltro filtro, CancellationToken ct)
    {
        ValidacionPaginacion.Validar(filtro).LanzarSiInvalido();
        return _productos.ListarAsync(filtro, ct);
    }

    public async Task<ProductoDto> ObtenerProductoAsync(long productoId, CancellationToken ct) =>
        await _productos.ObtenerAsync(productoId, ct) ?? throw new RecursoNoEncontradoException("Producto", productoId);

    public Task<ResultadoPaginado<ClienteDto>> ListarClientesAsync(ClienteFiltro filtro, CancellationToken ct)
    {
        ValidacionPaginacion.Validar(filtro).LanzarSiInvalido();
        return _clientes.ListarAsync(filtro, ct);
    }

    public async Task<ClienteDto> ObtenerClienteAsync(long clienteId, CancellationToken ct)
    {
        var cliente = await _clientes.ObtenerAsync(clienteId, ct) ?? throw new RecursoNoEncontradoException("Cliente", clienteId);
        return Mapear(cliente);
    }

    public async Task<IReadOnlyList<BodegaDto>> ListarBodegasAsync(bool? activa, CancellationToken ct)
    {
        var bodegas = await _bodegas.ListarAsync(activa, ct);
        return bodegas.Select(b => new BodegaDto
        {
            BodegaId = b.BodegaId,
            Nombre = b.Nombre,
            Ubicacion = b.Ubicacion,
            Activa = b.Activa
        }).ToList();
    }

    internal static ClienteDto Mapear(Cliente c) => new()
    {
        ClienteId = c.ClienteId,
        TipoIdentificacion = c.TipoIdentificacion,
        Identificacion = c.Identificacion,
        NombreRazonSocial = c.NombreRazonSocial,
        Direccion = c.Direccion,
        Correo = c.Correo,
        Telefono = c.Telefono,
        Activo = c.Activo
    };
}
