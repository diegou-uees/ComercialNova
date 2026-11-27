import { ClienteDto, FacturaDto, PedidoDto, ProblemaApi, ProductoDto, ResultadoPaginado, StockDto } from '../core/models/api.models';

// Datos con la forma exacta de los DTO del backend y valores de Comercial_Nova_Datos_Prueba.sql.

export function paginado<T>(items: T[], total = items.length, pagina = 1, tamanoPagina = 20): ResultadoPaginado<T> {
  return { items, pagina, tamanoPagina, totalRegistros: total, totalPaginas: Math.max(1, Math.ceil(total / tamanoPagina)) };
}

export const CLIENTE_MARIA: ClienteDto = {
  clienteId: 1, tipoIdentificacion: 'CEDULA', identificacion: 'DEMO-CLI-001', nombreRazonSocial: 'María Andrade',
  direccion: 'Guayaquil, Kennedy', correo: 'maria@clientes.example', telefono: '0990000001', activo: true,
};

export const PRODUCTO_LAPTOP: ProductoDto = {
  productoId: 1, sku: 'NOVA-LAP-001', nombre: 'Laptop 14 pulgadas i5 16GB', descripcion: 'Equipo de demostracion', precio: 799,
  activo: true, version: 1, categoriaId: 1, categoria: 'Laptops', proveedorId: 1, proveedor: 'Distribuidora TecnoAndes',
  creadoEn: '2026-11-19T17:00:00Z',
};

export const PRODUCTO_MOUSE: ProductoDto = {
  ...PRODUCTO_LAPTOP, productoId: 5, sku: 'NOVA-MOU-001', nombre: 'Mouse inalámbrico', precio: 19.5, categoriaId: 3, categoria: 'Periféricos',
};

export function stock(productoId: number, sku: string, fisico: number, reservado: number, bodegaId = 1): StockDto {
  return {
    productoId, sku, nombre: sku, bodegaId, bodega: bodegaId === 1 ? 'Bodega Principal' : 'Bodega Norte',
    cantidadFisica: fisico, cantidadReservada: reservado, cantidadDisponible: fisico - reservado,
  };
}

const BASE_PEDIDO: PedidoDto = {
  pedidoId: 4, fecha: '2026-11-19T17:05:00Z', estado: 'BORRADOR', clienteId: 1, cliente: 'María Andrade', bodegaId: 1,
  bodega: 'Bodega Principal', usuarioId: 2, usuario: 'Andrea Torres', subtotal: 799, impuesto: 0, total: 799, observaciones: null,
  detalles: [{ detalleId: 7, productoId: 1, sku: 'NOVA-LAP-001', descripcionSnapshot: 'Laptop 14 pulgadas i5 16GB', cantidad: 1, precioUnitario: 799, subtotal: 799 }],
  reservas: [], pago: null, facturaId: null,
};

export function pedidoBorrador(over: Partial<PedidoDto> = {}): PedidoDto {
  return { ...BASE_PEDIDO, ...over };
}

export function pedidoReservado(venceEnMinutos = 30, over: Partial<PedidoDto> = {}): PedidoDto {
  const ahora = Date.now();
  return {
    ...BASE_PEDIDO, estado: 'RESERVADO',
    reservas: [{
      reservaId: 9, detalleId: 7, productoId: 1, bodegaId: 1, cantidad: 1,
      fechaReserva: new Date(ahora - 60_000).toISOString(),
      fechaVencimiento: new Date(ahora + venceEnMinutos * 60_000).toISOString(), estado: 'ACTIVA',
    }],
    ...over,
  };
}

export function pedidoFacturado(): PedidoDto {
  const p = pedidoReservado();
  return {
    ...p, estado: 'FACTURADO', facturaId: 3,
    pago: { pagoId: 3, fecha: '2026-11-19T17:10:00Z', monto: 799, metodo: 'EFECTIVO', referencia: 'CAJA-1', estado: 'CONFIRMADO' },
  };
}

export const FACTURA: FacturaDto = {
  facturaId: 2, pedidoId: 2, clienteId: 2, cliente: 'José Paredes', identificacion: 'DEMO-CLI-002', numero: 'INT-0000000002',
  fecha: '2026-11-19T17:35:44Z', subtotal: 318, impuesto: 0, total: 318, estado: 'EMITIDA',
  aviso: 'Documento interno de demostracion. No es un comprobante electronico autorizado por el SRI.',
  detalles: [{ detalleFacturaId: 2, productoId: 3, sku: 'NOVA-MON-001', descripcionSnapshot: 'Monitor 24 pulgadas FHD', cantidad: 2, precioUnitario: 159, subtotal: 318 }],
};

/** Respuesta real de FabricaProblemas para STOCK_INSUFICIENTE. */
export const PROBLEMA_STOCK: ProblemaApi = {
  title: 'Stock insuficiente', status: 409,
  detail: 'Stock insuficiente para NOVA-LAP-001 (Laptop 14 pulgadas i5 16GB): solicitado 1, disponible 0. No se reservo ningun producto del pedido.',
  instance: '/api/pedidos/5/reservar', codigo: 'STOCK_INSUFICIENTE', traceId: '00-abc-01',
  producto: { productoId: 1, sku: 'NOVA-LAP-001', nombre: 'Laptop 14 pulgadas i5 16GB', bodegaId: 1, cantidadSolicitada: 1, cantidadDisponible: 0 },
};
