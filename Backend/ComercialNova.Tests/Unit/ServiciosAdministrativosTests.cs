using System.Text;
using ComercialNova.Application.DTOs.Inventario;
using ComercialNova.Application.DTOs.Seguridad;
using ComercialNova.Application.Exceptions;
using ComercialNova.Application.Interfaces;
using ComercialNova.Application.Services;
using ComercialNova.Application.Validators;
using ComercialNova.Tests.Fakes;
using Xunit;

namespace ComercialNova.Tests.Unit;

/// <summary>
/// Lógica que antes estaba en los controladores (sesión, administración, movimientos manuales y Kardex CSV)
/// y ahora vive en servicios de Application.
/// </summary>
public sealed class ServiciosAdministrativosTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;

    private static CredencialUsuario Bodega() => new()
    { UsuarioId = 4, NombreUsuario = "bodega", Nombre = "Bodega", Correo = "bodega@comercialnova.example", Rol = "BODEGUERO", ClaveHash = "hash:Inicial123" };

    [Fact]
    public async Task Login_devuelve_token_y_usuario_publico_y_rechaza_clave_o_usuario_incorrectos()
    {
        var credenciales = new CredencialesFalsas(Bodega());
        var auth = new AuthService(credenciales, new HashClavesFalso(), new EmisorTokenFalso(), new UsuarioActualFalso { UsuarioId = 4 });

        var sesion = await auth.IniciarSesionAsync("  bodega ", "Inicial123", Ct);
        Assert.Equal("token-de-4", sesion.Token);
        Assert.Equal(new UsuarioPublico(4, "bodega", "Bodega", "bodega@comercialnova.example", "BODEGUERO"), sesion.Usuario);
        Assert.Equal("bodega", credenciales.UltimaBusqueda);

        var error = await Assert.ThrowsAsync<NoAutenticadoException>(() => auth.IniciarSesionAsync("bodega", "Otra12345", Ct));
        Assert.Equal("Usuario o contraseña incorrectos.", error.Message);
        await Assert.ThrowsAsync<NoAutenticadoException>(() => auth.IniciarSesionAsync("nadie", "Inicial123", Ct));
    }

    [Fact]
    public async Task Cambio_de_clave_valida_la_actual_rechaza_repetirla_y_detecta_otro_cambio()
    {
        var credenciales = new CredencialesFalsas(Bodega());
        var auth = new AuthService(credenciales, new HashClavesFalso(), new EmisorTokenFalso(), new UsuarioActualFalso { UsuarioId = 4 });

        await Assert.ThrowsAsync<ValidacionException>(() => auth.CambiarClaveAsync("Incorrecta1", "Nueva12345", Ct));
        await Assert.ThrowsAsync<ValidacionException>(() => auth.CambiarClaveAsync("Inicial123", "Inicial123", Ct));

        await auth.CambiarClaveAsync("Inicial123", "Nueva12345", Ct);
        Assert.Equal(("hash:Inicial123", "hash:Nueva12345"), credenciales.UltimoCambio);

        credenciales.RechazarCambio = true; // otra sesión cambió la clave entre la lectura y el UPDATE
        await Assert.ThrowsAsync<ConflictoException>(() => auth.CambiarClaveAsync("Nueva12345", "Otra123456", Ct));
    }

    [Fact]
    public async Task Usuario_actual_inexistente_responde_no_autenticado()
    {
        var auth = new AuthService(new CredencialesFalsas(), new HashClavesFalso(), new EmisorTokenFalso(), new UsuarioActualFalso { UsuarioId = 99 });
        await Assert.ThrowsAsync<NoAutenticadoException>(() => auth.ObtenerActualAsync(Ct));
    }

    [Theory]
    [InlineData("RESERVA_MINUTOS", " 45 ", "45")]
    [InlineData("STOCK_BAJO_UMBRAL", "0", "0")]
    [InlineData("ZONA_HORARIA", "Pacific/Galapagos", "Pacific/Galapagos")]
    public async Task Parametro_valido_se_guarda_normalizado_con_el_actor(string clave, string valor, string esperado)
    {
        var repo = new AdministracionFalsa();
        var admin = new AdministracionService(repo, new HashClavesFalso(), new UsuarioActualFalso { UsuarioId = 1 });
        await admin.ActualizarParametroAsync(clave, valor, Ct);
        Assert.Equal((1L, clave, esperado), repo.UltimoParametro);
    }

    [Theory]
    [InlineData("RESERVA_MINUTOS", "0")]
    [InlineData("RESERVA_MINUTOS", "1441")]
    [InlineData("RESERVA_MINUTOS", "abc")]
    [InlineData("NO_EXISTE", "5")]
    [InlineData("ZONA_HORARIA", "Europe/Madrid")]
    public async Task Parametro_fuera_de_rango_o_desconocido_se_rechaza(string clave, string valor)
    {
        var repo = new AdministracionFalsa();
        var admin = new AdministracionService(repo, new HashClavesFalso(), new UsuarioActualFalso { UsuarioId = 1 });
        await Assert.ThrowsAsync<ValidacionException>(() => admin.ActualizarParametroAsync(clave, valor, Ct));
        Assert.Null(repo.UltimoParametro);
    }

    [Fact]
    public async Task Alta_de_usuario_exige_clave_normaliza_datos_y_guarda_solo_el_hash()
    {
        var repo = new AdministracionFalsa();
        var admin = new AdministracionService(repo, new HashClavesFalso(), new UsuarioActualFalso { UsuarioId = 1 });

        await Assert.ThrowsAsync<ValidacionException>(() =>
            admin.CrearUsuarioAsync(new GuardarUsuarioRequest("Nuevo", "Nuevo", "n@x.ec", 2, " "), Ct));

        var id = await admin.CrearUsuarioAsync(new GuardarUsuarioRequest("Nuevo.User", " Nuevo ", " N@X.EC ", 2, "Clave12345"), Ct);
        Assert.Equal(10, id);
        Assert.Equal((1L, (long?)null, "nuevo.user", "Nuevo", "n@x.ec", 2L, "hash:Clave12345"), repo.UltimoGuardado);

        await admin.EditarUsuarioAsync(10, new GuardarUsuarioRequest("nuevo.user", "Nuevo", "n@x.ec", 3, "Ignorada123"), Ct);
        Assert.Null(repo.UltimoGuardado!.Value.Hash); // editar nunca cambia la clave

        await Assert.ThrowsAsync<RecursoNoEncontradoException>(() => admin.ObtenerUsuarioAsync(999, Ct));
        await Assert.ThrowsAsync<RecursoNoEncontradoException>(() => admin.ObtenerParametroAsync("NO_EXISTE", Ct));
    }

    [Fact]
    public async Task Movimiento_manual_usa_el_usuario_autenticado_y_el_kardex_csv_neutraliza_formulas()
    {
        var repo = new MovimientosFalsos();
        var servicio = new MovimientoManualService(repo, new MovimientoFiltroValidator(), new UsuarioActualFalso { UsuarioId = 4 });

        var id = await servicio.RegistrarAsync(new MovimientoManual(1, 1, "ENTRADA", 5, "OC-1", "Compra"), Ct);
        Assert.Equal(77, id);
        Assert.Equal(4, repo.UltimoActor);

        var bytes = await servicio.ExportarKardexCsvAsync(new MovimientoFiltro(), Ct);
        var bom = Encoding.UTF8.GetPreamble();
        Assert.True(bytes.Take(bom.Length).SequenceEqual(bom));
        var csv = Encoding.UTF8.GetString(bytes, bom.Length, bytes.Length - bom.Length);
        Assert.StartsWith("Id;Fecha UTC;SKU;Producto;Bodega;Tipo;Cantidad;Pedido;Usuario;Referencia;Motivo\r\n", csv);
        Assert.Contains("\"'=HYPERLINK(1)\"", csv); // una celda que empieza con = se prefija con apóstrofo
        Assert.Contains("\"Laptop \"\"Pro\"\"\"", csv); // las comillas se duplican

        repo.Exportables = 10001;
        await Assert.ThrowsAsync<ValidacionException>(() => servicio.ExportarKardexCsvAsync(new MovimientoFiltro(), Ct));
    }

    private sealed class CredencialesFalsas(params CredencialUsuario[] usuarios) : ICredencialesRepository
    {
        public string? UltimaBusqueda { get; private set; }
        public (string Anterior, string Nuevo)? UltimoCambio { get; private set; }
        public bool RechazarCambio { get; set; }

        public Task<CredencialUsuario?> BuscarAsync(string usuario, CancellationToken ct)
        {
            UltimaBusqueda = usuario;
            return Task.FromResult(usuarios.FirstOrDefault(u => u.NombreUsuario == usuario || u.Correo == usuario));
        }

        public Task<CredencialUsuario?> ObtenerAsync(long id, CancellationToken ct) =>
            Task.FromResult(usuarios.FirstOrDefault(u => u.UsuarioId == id));

        public Task<bool> CambiarAsync(long id, string anterior, string nuevo, CancellationToken ct)
        {
            if (RechazarCambio) return Task.FromResult(false);
            UltimoCambio = (anterior, nuevo);
            usuarios.First(u => u.UsuarioId == id).ClaveHash = nuevo;
            return Task.FromResult(true);
        }
    }

    private sealed class AdministracionFalsa : IAdministracionRepository
    {
        public (long Actor, string Clave, string Valor)? UltimoParametro { get; private set; }
        public (long Actor, long? Id, string Usuario, string Nombre, string Correo, long Rol, string? Hash)? UltimoGuardado { get; private set; }

        public Task<IEnumerable<UsuarioAdmin>> Usuarios(CancellationToken ct) =>
            Task.FromResult<IEnumerable<UsuarioAdmin>>(new[] { new UsuarioAdmin(1, 1, "admin", "Admin", "admin@x.ec", true, "ADMINISTRADOR") });
        public Task<IEnumerable<RolAdmin>> Roles(CancellationToken ct) => Task.FromResult<IEnumerable<RolAdmin>>(Array.Empty<RolAdmin>());
        public Task<IEnumerable<ParametroAdmin>> Parametros(CancellationToken ct) =>
            Task.FromResult<IEnumerable<ParametroAdmin>>(new[] { new ParametroAdmin("RESERVA_MINUTOS", "30", null) });

        public Task<long> Guardar(long actor, long? id, string usuario, string nombre, string correo, long rol, string? hash, CancellationToken ct)
        {
            UltimoGuardado = (actor, id, usuario, nombre, correo, rol, hash);
            return Task.FromResult(id ?? 10L);
        }

        public Task Estado(long actor, long id, bool activo, CancellationToken ct) => Task.CompletedTask;
        public Task Clave(long actor, long id, string hash, CancellationToken ct) => Task.CompletedTask;

        public Task Parametro(long actor, string clave, string valor, CancellationToken ct)
        {
            UltimoParametro = (actor, clave, valor);
            return Task.CompletedTask;
        }
    }

    private sealed class MovimientosFalsos : IMovimientoManualRepository
    {
        public long? UltimoActor { get; private set; }
        public int Exportables { get; set; } = 2;

        public Task<IReadOnlyList<MovimientoInventarioDto>> ExportarAsync(MovimientoFiltro filtro, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<MovimientoInventarioDto>>(Enumerable.Range(1, Exportables).Select(i => new MovimientoInventarioDto
            {
                MovimientoId = i, Sku = "NOVA-LAP-001", Producto = i == 1 ? "Laptop \"Pro\"" : "Laptop", Bodega = "Bodega Principal",
                Tipo = "ENTRADA", Cantidad = 5, Fecha = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
                Referencia = i == 1 ? "=HYPERLINK(1)" : "OC-1", Observaciones = "Compra"
            }).ToList());

        public Task<long> RegistrarAsync(MovimientoManual movimiento, long actor, CancellationToken ct)
        {
            UltimoActor = actor;
            return Task.FromResult(77L);
        }
    }
}
