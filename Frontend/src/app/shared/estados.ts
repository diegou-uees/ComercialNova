import { EstadoPedido, EstadoReserva, TipoMovimiento } from '../core/models/api.models';

export type TonoEstado = 'exito' | 'advertencia' | 'error' | 'info' | 'neutro';

export interface PresentacionEstado {
  etiqueta: string;
  tono: TonoEstado;
  icono: string;
  descripcion: string;
}

/** Presentacion de los estados reales del backend. El codigo se muestra siempre junto a la etiqueta. */
export const PRESENTACION_PEDIDO: Record<EstadoPedido, PresentacionEstado> = {
  BORRADOR: { etiqueta: 'Borrador', tono: 'neutro', icono: 'edit_note', descripcion: 'Registrado; no reserva inventario.' },
  RESERVADO: { etiqueta: 'Reservado', tono: 'info', icono: 'lock_clock', descripcion: 'Inventario reservado hasta el vencimiento.' },
  RESERVA_VENCIDA: { etiqueta: 'Reserva vencida', tono: 'advertencia', icono: 'timer_off', descripcion: 'La reserva expiró sin pago y se liberó el stock.' },
  PAGADO: { etiqueta: 'Pagado', tono: 'exito', icono: 'paid', descripcion: 'Estado transitorio dentro del pago.' },
  FACTURADO: { etiqueta: 'Pagado y facturado', tono: 'exito', icono: 'request_quote', descripcion: 'Pago simulado registrado y factura interna emitida.' },
  ENTREGADO: { etiqueta: 'Entregado', tono: 'exito', icono: 'task_alt', descripcion: 'Stock físico descontado y Kardex registrado.' },
  CANCELADO: { etiqueta: 'Cancelado', tono: 'error', icono: 'block', descripcion: 'Cancelado sin pago; reservas liberadas.' },
};

export const PRESENTACION_RESERVA: Record<EstadoReserva, PresentacionEstado> = {
  ACTIVA: { etiqueta: 'Activa', tono: 'info', icono: 'lock_clock', descripcion: 'Cuenta como stock reservado.' },
  CONSUMIDA: { etiqueta: 'Consumida', tono: 'exito', icono: 'task_alt', descripcion: 'Usada en la entrega.' },
  LIBERADA: { etiqueta: 'Liberada', tono: 'neutro', icono: 'lock_open', descripcion: 'Liberada por cancelación.' },
  VENCIDA: { etiqueta: 'Vencida', tono: 'advertencia', icono: 'timer_off', descripcion: 'Expiró sin pago.' },
};

export const PRESENTACION_MOVIMIENTO: Record<TipoMovimiento, PresentacionEstado> = {
  ENTRADA: { etiqueta: 'Entrada', tono: 'exito', icono: 'south_west', descripcion: 'Ingreso de inventario.' },
  SALIDA: { etiqueta: 'Salida', tono: 'info', icono: 'north_east', descripcion: 'Salida por entrega.' },
  AJUSTE_POS: { etiqueta: 'Ajuste +', tono: 'exito', icono: 'add', descripcion: 'Ajuste positivo.' },
  AJUSTE_NEG: { etiqueta: 'Ajuste −', tono: 'advertencia', icono: 'remove', descripcion: 'Ajuste negativo.' },
};

export function presentacionPedido(estado: string): PresentacionEstado {
  return PRESENTACION_PEDIDO[estado as EstadoPedido] ?? { etiqueta: estado, tono: 'neutro', icono: 'help', descripcion: '' };
}

export function presentacionReserva(estado: string): PresentacionEstado {
  return PRESENTACION_RESERVA[estado as EstadoReserva] ?? { etiqueta: estado, tono: 'neutro', icono: 'help', descripcion: '' };
}

export function presentacionMovimiento(tipo: string): PresentacionEstado {
  return PRESENTACION_MOVIMIENTO[tipo as TipoMovimiento] ?? { etiqueta: tipo, tono: 'neutro', icono: 'help', descripcion: '' };
}
