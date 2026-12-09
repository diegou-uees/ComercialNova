using ComercialNova.Application.DTOs.Catalogo;
using ComercialNova.Application.DTOs.Comunes;
using ComercialNova.Application.Exceptions;
using ComercialNova.Application.Interfaces;
using ComercialNova.Domain.Entities;
using ComercialNova.Infrastructure.Data;
using Dapper;

namespace ComercialNova.Infrastructure.Repositories;

public sealed class ProductoRepository : IProductoRepository
{
    private const string Seleccion = """
        SELECT p.producto_id, p.sku, p.nombre, p.descripcion, p.precio, p.activo, p.version, p.creado_en,
               p.categoria_id, c.nombre AS categoria, p.proveedor_id, pr.nombre AS proveedor
        FROM nova.producto p
        LEFT JOIN nova.categoria c ON c.categoria_id = p.categoria_id
        LEFT JOIN nova.proveedor pr ON pr.proveedor_id = p.proveedor_id
        """;

    private const string Filtro = """
        WHERE (@Patron::text IS NULL OR p.nombre ILIKE @Patron OR p.sku ILIKE @Patron)
          AND (@CategoriaId::bigint IS NULL OR p.categoria_id = @CategoriaId)
          AND (@Activo::boolean IS NULL OR p.activo = @Activo)
        """;

    private readonly BaseDatos _db;

    public ProductoRepository(BaseDatos db) => _db = db;

    public Task<ResultadoPaginado<ProductoDto>> ListarAsync(ProductoFiltro filtro, CancellationToken ct)
    {
        var parametros = new
        {
            Patron = SqlTexto.PatronContiene(filtro.Texto),
            filtro.CategoriaId,
            filtro.Activo,
            Limite = filtro.TamanoPagina,
            filtro.Desplazamiento
        };

        return _db.ConsultarAsync(async cn =>
        {
            var total = await cn.ExecuteScalarAsync<long>(_db.Comando(
                $"SELECT count(*) FROM nova.producto p {Filtro}", parametros, ct));
            var items = await cn.QueryAsync<ProductoDto>(_db.Comando(
                $"{Seleccion} {Filtro} ORDER BY p.nombre, p.producto_id LIMIT @Limite OFFSET @Desplazamiento", parametros, ct));
            return new ResultadoPaginado<ProductoDto>(items.AsList(), filtro.Pagina, filtro.TamanoPagina, total);
        }, ct);
    }

    public Task<ProductoDto?> ObtenerAsync(long productoId, CancellationToken ct) =>
        _db.ConsultarAsync(cn => cn.QuerySingleOrDefaultAsync<ProductoDto>(_db.Comando(
            $"{Seleccion} WHERE p.producto_id = @ProductoId", new { ProductoId = productoId }, ct)), ct);

    public Task<IReadOnlyList<Producto>> ObtenerPorIdsAsync(IReadOnlyCollection<long> productoIds, CancellationToken ct) =>
        _db.ConsultarAsync<IReadOnlyList<Producto>>(async cn =>
        {
            var filas = await cn.QueryAsync<Producto>(_db.Comando("""
                SELECT producto_id, categoria_id, proveedor_id, sku, nombre, descripcion, precio, activo, version, creado_en
                FROM nova.producto
                WHERE producto_id = ANY(@Ids)
                """, new { Ids = productoIds.ToArray() }, ct));
            return filas.AsList();
        }, ct);

    public Task ActualizarAsync(long productoId, ActualizarProductoRequest datos, long usuarioId, CancellationToken ct) =>
        _db.EnTransaccionAsync(async (cn, tx) =>
        {
            // Control optimista: "AND version = @Version" hace que el UPDATE no afecte filas si otro usuario
            // guardo antes. Si dos transacciones llegan a la vez, la segunda espera el bloqueo de fila y, en
            // READ COMMITTED, reevalua la condicion sobre la version ya confirmada: no encuentra la fila.
            var nuevaVersion = await cn.ExecuteScalarAsync<int?>(_db.Comando("""
                UPDATE nova.producto
                SET nombre = @Nombre, descripcion = @Descripcion, precio = @Precio, activo = @Activo,
                    version = version + 1
                WHERE producto_id = @ProductoId AND version = @Version
                RETURNING version
                """, new { ProductoId = productoId, datos.Nombre, datos.Descripcion, datos.Precio, datos.Activo, datos.Version }, ct, tx));

            if (nuevaVersion is null)
            {
                var actual = await cn.ExecuteScalarAsync<int?>(_db.Comando(
                    "SELECT version FROM nova.producto WHERE producto_id = @ProductoId",
                    new { ProductoId = productoId }, ct, tx));
                throw actual is null
                    ? new RecursoNoEncontradoException("Producto", productoId)
                    : new VersionDesactualizadaException("Producto", productoId, datos.Version, actual.Value);
            }

            await AuditoriaSql.RegistrarAsync(_db, cn, tx, usuarioId, Auditoria.EntidadProducto, productoId, "MODIFICAR",
                new { versionAnterior = datos.Version, versionNueva = nuevaVersion, datos.Nombre, datos.Precio, datos.Activo }, ct);
            return nuevaVersion.Value;
        }, ct);
}

public sealed class ClienteRepository : IClienteRepository
{
    private const string Columnas = """
        SELECT cliente_id, tipo_identificacion, identificacion, nombre_razon_social, direccion, correo, telefono, activo
        FROM nova.cliente
        """;

    private const string Filtro = """
        WHERE (@Patron::text IS NULL OR identificacion ILIKE @Patron OR nombre_razon_social ILIKE @Patron)
          AND (@Activo::boolean IS NULL OR activo = @Activo)
        """;

    private readonly BaseDatos _db;

    public ClienteRepository(BaseDatos db) => _db = db;

    public Task<ResultadoPaginado<ClienteDto>> ListarAsync(ClienteFiltro filtro, CancellationToken ct)
    {
        var parametros = new
        {
            Patron = SqlTexto.PatronContiene(filtro.Texto),
            filtro.Activo,
            Limite = filtro.TamanoPagina,
            filtro.Desplazamiento
        };

        return _db.ConsultarAsync(async cn =>
        {
            var total = await cn.ExecuteScalarAsync<long>(_db.Comando($"SELECT count(*) FROM nova.cliente {Filtro}", parametros, ct));
            var items = await cn.QueryAsync<ClienteDto>(_db.Comando(
                $"{Columnas} {Filtro} ORDER BY nombre_razon_social, cliente_id LIMIT @Limite OFFSET @Desplazamiento", parametros, ct));
            return new ResultadoPaginado<ClienteDto>(items.AsList(), filtro.Pagina, filtro.TamanoPagina, total);
        }, ct);
    }

    public Task<Cliente?> ObtenerAsync(long clienteId, CancellationToken ct) =>
        _db.ConsultarAsync(cn => cn.QuerySingleOrDefaultAsync<Cliente>(_db.Comando(
            $"{Columnas} WHERE cliente_id = @ClienteId", new { ClienteId = clienteId }, ct)), ct);
}

public sealed class BodegaRepository : IBodegaRepository
{
    private readonly BaseDatos _db;

    public BodegaRepository(BaseDatos db) => _db = db;

    public Task<IReadOnlyList<Bodega>> ListarAsync(bool? activa, CancellationToken ct) =>
        _db.ConsultarAsync<IReadOnlyList<Bodega>>(async cn =>
        {
            var filas = await cn.QueryAsync<Bodega>(_db.Comando("""
                SELECT bodega_id, nombre, ubicacion, activa
                FROM nova.bodega
                WHERE (@Activa::boolean IS NULL OR activa = @Activa)
                ORDER BY nombre
                """, new { Activa = activa }, ct));
            return filas.AsList();
        }, ct);

    public Task<Bodega?> ObtenerAsync(long bodegaId, CancellationToken ct) =>
        _db.ConsultarAsync(cn => cn.QuerySingleOrDefaultAsync<Bodega>(_db.Comando(
            "SELECT bodega_id, nombre, ubicacion, activa FROM nova.bodega WHERE bodega_id = @BodegaId",
            new { BodegaId = bodegaId }, ct)), ct);
}

public sealed class UsuarioRepository : IUsuarioRepository
{
    private readonly BaseDatos _db;

    public UsuarioRepository(BaseDatos db) => _db = db;

    // clave_hash no se selecciona nunca.
    public Task<Application.DTOs.Seguridad.UsuarioAutenticado?> ObtenerActivoAsync(long usuarioId, CancellationToken ct) =>
        _db.ConsultarAsync(cn => cn.QuerySingleOrDefaultAsync<Application.DTOs.Seguridad.UsuarioAutenticado>(_db.Comando("""
            SELECT u.usuario_id, u.nombre, u.correo, r.nombre AS rol
            FROM nova.usuario u
            JOIN nova.rol r ON r.rol_id = u.rol_id
            WHERE u.usuario_id = @UsuarioId AND u.activo
            """, new { UsuarioId = usuarioId }, ct)), ct);
}
