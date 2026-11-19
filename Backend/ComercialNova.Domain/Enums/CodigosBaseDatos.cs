namespace ComercialNova.Domain.Enums;

/// <summary>
/// Conversion entre los enums del dominio y los codigos de texto que exigen los CHECK de PostgreSQL.
/// Los codigos deben coincidir exactamente con el script <c>Comercial_Nova_PostgreSQL.sql</c>.
/// </summary>
public static class CodigosBaseDatos
{
    private static readonly IReadOnlyDictionary<EstadoPedido, string> EstadosPedido = new Dictionary<EstadoPedido, string>
    {
        [EstadoPedido.Borrador] = "BORRADOR",
        [EstadoPedido.Reservado] = "RESERVADO",
        [EstadoPedido.ReservaVencida] = "RESERVA_VENCIDA",
        [EstadoPedido.Pagado] = "PAGADO",
        [EstadoPedido.Facturado] = "FACTURADO",
        [EstadoPedido.Entregado] = "ENTREGADO",
        [EstadoPedido.Cancelado] = "CANCELADO"
    };

    private static readonly IReadOnlyDictionary<EstadoReserva, string> EstadosReserva = new Dictionary<EstadoReserva, string>
    {
        [EstadoReserva.Activa] = "ACTIVA",
        [EstadoReserva.Consumida] = "CONSUMIDA",
        [EstadoReserva.Liberada] = "LIBERADA",
        [EstadoReserva.Vencida] = "VENCIDA"
    };

    private static readonly IReadOnlyDictionary<TipoMovimiento, string> TiposMovimiento = new Dictionary<TipoMovimiento, string>
    {
        [TipoMovimiento.Entrada] = "ENTRADA",
        [TipoMovimiento.Salida] = "SALIDA",
        [TipoMovimiento.AjustePositivo] = "AJUSTE_POS",
        [TipoMovimiento.AjusteNegativo] = "AJUSTE_NEG"
    };

    private static readonly IReadOnlyDictionary<MetodoPago, string> MetodosPago = new Dictionary<MetodoPago, string>
    {
        [MetodoPago.Efectivo] = "EFECTIVO",
        [MetodoPago.Tarjeta] = "TARJETA",
        [MetodoPago.Transferencia] = "TRANSFERENCIA"
    };

    public static string ACodigo(this EstadoPedido valor) => EstadosPedido[valor];
    public static string ACodigo(this EstadoReserva valor) => EstadosReserva[valor];
    public static string ACodigo(this TipoMovimiento valor) => TiposMovimiento[valor];
    public static string ACodigo(this MetodoPago valor) => MetodosPago[valor];

    public static IEnumerable<string> CodigosEstadoPedido => EstadosPedido.Values;
    public static IEnumerable<string> CodigosTipoMovimiento => TiposMovimiento.Values;

    public static bool IntentarEstadoPedido(string? codigo, out EstadoPedido estado) => Buscar(EstadosPedido, codigo, out estado);
    public static bool IntentarTipoMovimiento(string? codigo, out TipoMovimiento tipo) => Buscar(TiposMovimiento, codigo, out tipo);

    public static EstadoPedido EstadoPedidoDesde(string codigo) =>
        IntentarEstadoPedido(codigo, out var estado)
            ? estado
            : throw new ArgumentOutOfRangeException(nameof(codigo), codigo, "Estado de pedido desconocido.");

    private static bool Buscar<T>(IReadOnlyDictionary<T, string> mapa, string? codigo, out T valor) where T : struct
    {
        foreach (var (clave, texto) in mapa)
        {
            if (string.Equals(texto, codigo, StringComparison.Ordinal))
            {
                valor = clave;
                return true;
            }
        }

        valor = default;
        return false;
    }
}
