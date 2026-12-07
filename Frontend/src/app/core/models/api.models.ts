/**
 * Contratos de la API ComercialNova (ASP.NET Core 8).
 * Transcritos campo por campo de ComercialNova.Application/DTOs. Nombres en camelCase,
 * enums como texto (UpperSnakeCase), fechas ISO 8601 en UTC.
 * No agregar propiedades que el backend no envie.
 */

// ---- Codigos de estado (CHECK de PostgreSQL) ----
export const ESTADOS_PEDIDO = [
  'BORRADOR', 'RESERVADO', 'RESERVA_VENCIDA', 'PAGADO', 'FACTURADO', 'ENTREGADO', 'CANCELADO',
] as const;
export type EstadoPedido = (typeof ESTADOS_PEDIDO)[number];

export const ESTADOS_RESERVA = ['ACTIVA', 'CONSUMIDA', 'LIBERADA', 'VENCIDA'] as const;
export type EstadoReserva = (typeof ESTADOS_RESERVA)[number];

export const TIPOS_MOVIMIENTO = ['ENTRADA', 'SALIDA', 'AJUSTE_POS', 'AJUSTE_NEG'] as const;
export type TipoMovimiento = (typeof TIPOS_MOVIMIENTO)[number];

/** Enum MetodoPago serializado con UpperSnakeCaseNamingPolicy. */
export const METODOS_PAGO = ['EFECTIVO', 'TARJETA', 'TRANSFERENCIA'] as const;
export type MetodoPago = (typeof METODOS_PAGO)[number];

// ---- Comunes ----
export interface ResultadoPaginado<T> {
  items: T[];
  pagina: number;
  tamanoPagina: number;
  totalRegistros: number;
  totalPaginas: number;
}

export interface PaginacionQuery {
  pagina?: number;
  /** 1 a 100 */
  tamanoPagina?: number;
}

export const TAMANO_PAGINA_MAXIMO = 100;

// ---- Catalogo ----
export interface ProductoDto {
  productoId: number;
  sku: string;
  nombre: string;
  descripcion: string | null;
  precio: number;
  activo: boolean;
  version: number;
  categoriaId: number | null;
  categoria: string | null;
  proveedorId: number | null;
  proveedor: string | null;
  creadoEn: string;
}

/** Cuerpo de PUT /api/productos/{id}. `version` es la que se leyo: si otro guardo antes, 409 VERSION_DESACTUALIZADA. */
export interface ActualizarProductoRequest {
  nombre: string;
  descripcion: string | null;
  precio: number;
  activo: boolean;
  version: number;
}

export interface ProductoFiltro extends PaginacionQuery {
  texto?: string | null;
  categoriaId?: number | null;
  activo?: boolean | null;
}

export interface ClienteDto {
  clienteId: number;
  tipoIdentificacion: string;
  identificacion: string;
  nombreRazonSocial: string;
  direccion: string | null;
  correo: string | null;
  telefono: string | null;
  activo: boolean;
}

export interface ClienteFiltro extends PaginacionQuery {
  texto?: string | null;
  activo?: boolean | null;
}

export interface BodegaDto {
  bodegaId: number;
  nombre: string;
  ubicacion: string | null;
  activa: boolean;
}

// ---- Inventario ----
/** Fila de nova.v_stock. cantidadDisponible = cantidadFisica - cantidadReservada (calculado por la BD). */
export interface StockDto {
  productoId: number;
  sku: string;
  nombre: string;
  bodegaId: number;
  bodega: string;
  cantidadFisica: number;
  cantidadReservada: number;
  cantidadDisponible: number;
}

export interface StockFiltro extends PaginacionQuery {
  productoId?: number | null;
  bodegaId?: number | null;
  sku?: string | null;
  soloDisponibles?: boolean | null;
}

export interface MovimientoInventarioDto {
  movimientoId: number;
  productoId: number;
  sku: string;
  producto: string;
  bodegaId: number;
  bodega: string;
  pedidoId: number | null;
  tipo: TipoMovimiento;
  cantidad: number;
  fecha: string;
  usuarioId: number | null;
  usuario: string | null;
  referencia: string | null;
  observaciones: string | null;
}

export interface MovimientoFiltro extends PaginacionQuery {
  productoId?: number | null;
  bodegaId?: number | null;
  pedidoId?: number | null;
  tipo?: TipoMovimiento | null;
  /** ISO 8601 con zona; inclusiva */
  desde?: string | null;
  /** ISO 8601 con zona; exclusiva */
  hasta?: string | null;
}

// ---- Pedidos ----
export interface PedidoResumenDto {
  pedidoId: number;
  fecha: string;
  estado: EstadoPedido;
  clienteId: number;
  cliente: string;
  bodegaId: number;
  bodega: string;
  usuarioId: number;
  usuario: string;
  subtotal: number;
  impuesto: number;
  total: number;
  observaciones: string | null;
}

export interface DetallePedidoDto {
  detalleId: number;
  productoId: number;
  sku: string;
  descripcionSnapshot: string;
  cantidad: number;
  precioUnitario: number;
  subtotal: number;
}

export interface ReservaDto {
  reservaId: number;
  detalleId: number;
  productoId: number;
  bodegaId: number;
  cantidad: number;
  fechaReserva: string;
  fechaVencimiento: string;
  estado: EstadoReserva;
}

export interface PagoDto {
  pagoId: number;
  fecha: string;
  monto: number;
  metodo: string;
  referencia: string | null;
  estado: string;
}

export interface PedidoDto extends PedidoResumenDto {
  detalles: DetallePedidoDto[];
  reservas: ReservaDto[];
  pago: PagoDto | null;
  facturaId: number | null;
}

export interface PedidoFiltro extends PaginacionQuery {
  estado?: EstadoPedido | null;
  clienteId?: number | null;
  bodegaId?: number | null;
  desde?: string | null;
  hasta?: string | null;
}

/** POST /api/pedidos. No incluye precios: el servidor los toma de nova.producto. */
export interface CrearPedidoRequest {
  clienteId: number;
  bodegaId: number;
  observaciones?: string | null;
  lineas: LineaPedidoRequest[];
}

export interface LineaPedidoRequest {
  productoId: number;
  cantidad: number;
}

/** POST /api/pedidos/{id}/pagar. El monto es siempre el total del pedido. */
export interface PagarPedidoRequest {
  metodo: MetodoPago;
  referencia?: string | null;
}

// ---- Facturas ----
export interface DetalleFacturaDto {
  detalleFacturaId: number;
  productoId: number;
  sku: string;
  descripcionSnapshot: string;
  cantidad: number;
  precioUnitario: number;
  subtotal: number;
}

export interface FacturaDto {
  facturaId: number;
  pedidoId: number;
  clienteId: number;
  cliente: string;
  identificacion: string;
  numero: string;
  fecha: string;
  subtotal: number;
  impuesto: number;
  total: number;
  estado: string;
  /** Texto legal del backend: documento interno, no comprobante SRI. */
  aviso: string;
  detalles: DetalleFacturaDto[];
}

// ---- Errores (application/problem+json, ver FabricaProblemas.cs) ----
export interface ProductoStockProblema {
  productoId: number;
  sku: string | null;
  nombre: string | null;
  bodegaId: number;
  cantidadSolicitada: number | null;
  cantidadDisponible: number | null;
}

export interface ProblemaApi {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  instance?: string;
  codigo?: string;
  traceId?: string;
  /** Solo en 400 (ValidationProblemDetails). Claves como "Lineas[0].Cantidad". */
  errors?: Record<string, string[]>;
  /** Solo en 409 STOCK_INSUFICIENTE. */
  producto?: ProductoStockProblema;
  /** Solo en 409 VERSION_DESACTUALIZADA (control optimista). */
  versionEnviada?: number;
  versionActual?: number;
}

/** Codigos de error estables documentados en el README del backend. */
export type CodigoErrorApi =
  | 'VALIDACION' | 'NO_AUTENTICADO' | 'NO_ENCONTRADO'
  | 'STOCK_INSUFICIENTE' | 'ESTADO_INVALIDO' | 'RESERVA_NO_VIGENTE' | 'RESERVA_NO_RENOVABLE'
  | 'SIN_RESERVA_ACTIVA' | 'RESERVA_ACTIVA_EXISTENTE' | 'PEDIDO_SIN_PRODUCTOS' | 'PRODUCTO_INACTIVO'
  | 'DATOS_INACTIVOS' | 'CONCURRENCIA' | 'DUPLICADO'
  | 'INTEGRIDAD_DATOS' | 'CONFIGURACION' | 'ERROR_INTERNO' | 'SERVICIO_NO_DISPONIBLE';
