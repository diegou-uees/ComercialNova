import { environment } from '../../../environments/environment';
import { PedidoDto } from '../../core/models/api.models';

/**
 * Reglas de presentacion que REPLICAN las precondiciones de las funciones PostgreSQL para habilitar
 * o deshabilitar botones. No sustituyen la validacion del servidor: el POST puede ser rechazado igualmente.
 */
export function puedeReservar(p: PedidoDto): boolean {
  return p.estado === 'BORRADOR' || (p.estado === 'RESERVA_VENCIDA' && environment.permitirRenovarReservaVencida);
}

export function puedeCancelar(p: PedidoDto): boolean {
  return p.estado === 'BORRADOR' || p.estado === 'RESERVADO' || p.estado === 'RESERVA_VENCIDA';
}

export function puedeEntregar(p: PedidoDto): boolean {
  return p.estado === 'FACTURADO';
}

/** Vencimiento mas cercano entre las reservas activas. */
export function vencimientoReserva(p: PedidoDto): Date | null {
  const activas = p.reservas.filter((r) => r.estado === 'ACTIVA');
  if (!activas.length) return null;
  return new Date(Math.min(...activas.map((r) => new Date(r.fechaVencimiento).getTime())));
}

export type EstadoReservaPago = 'vigente' | 'vencida' | 'incompleta' | 'sin-reserva' | 'no-aplica';

/**
 * Evalua con los datos devueltos por el servidor si el pedido esta en condiciones de pagarse:
 * estado RESERVADO y una reserva ACTIVA, completa y no vencida por cada linea (igual que nova.confirmar_pago).
 */
export function evaluarReservaParaPago(p: PedidoDto, ahora: Date = new Date()): EstadoReservaPago {
  if (p.estado !== 'RESERVADO') return p.estado === 'BORRADOR' || p.estado === 'RESERVA_VENCIDA' ? 'sin-reserva' : 'no-aplica';
  const activas = p.reservas.filter((r) => r.estado === 'ACTIVA');
  if (!activas.length) return 'sin-reserva';
  const completa = p.detalles.every((d) => activas.some((r) => r.detalleId === d.detalleId && r.cantidad === d.cantidad));
  if (!completa) return 'incompleta';
  const vencida = activas.some((r) => new Date(r.fechaVencimiento).getTime() <= ahora.getTime());
  return vencida ? 'vencida' : 'vigente';
}

export function minutosRestantes(fecha: Date | null, ahora: Date = new Date()): number | null {
  return fecha ? Math.floor((fecha.getTime() - ahora.getTime()) / 60000) : null;
}
