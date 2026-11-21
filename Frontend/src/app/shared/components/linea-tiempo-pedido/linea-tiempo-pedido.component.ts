import { Component, computed, input } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { EstadoPedido, PedidoDto } from '../../../core/models/api.models';
import { FechaPipe } from '../../pipes/fecha.pipe';

type EstadoPaso = 'completo' | 'actual' | 'pendiente' | 'interrumpido';

interface Paso {
  clave: string;
  titulo: string;
  icono: string;
  estado: EstadoPaso;
  fecha: string | null;
  detalle: string;
  /** Vencimiento de la reserva vigente (solo paso de reserva en estado RESERVADO). */
  vence?: string | null;
}

const ORDEN: EstadoPedido[] = ['BORRADOR', 'RESERVADO', 'FACTURADO', 'ENTREGADO'];

/**
 * Linea de tiempo con los estados reales del backend. PAGADO es transitorio en nova.confirmar_pago
 * (termina en FACTURADO), por eso pago y factura forman un solo paso.
 */
@Component({
  selector: 'cn-linea-tiempo-pedido',
  imports: [MatIconModule, FechaPipe],
  template: `
    <ol class="linea" aria-label="Proceso comercial del pedido">
      @for (paso of pasos(); track paso.clave) {
        <li [class]="'paso paso--' + paso.estado" [attr.aria-current]="paso.estado === 'actual' ? 'step' : null">
          <span class="marca" aria-hidden="true"><mat-icon>{{ paso.icono }}</mat-icon></span>
          <div class="texto">
            <span class="titulo">{{ paso.titulo }}</span>
            <span class="sr-only">({{ etiquetaEstado(paso.estado) }})</span>
            @if (paso.fecha) { <span class="fecha">{{ paso.fecha | fecha }}</span> }
            @if (paso.vence) { <span class="detalle vence">Vence {{ paso.vence | fecha }}</span> }
            @if (paso.detalle) { <span class="detalle">{{ paso.detalle }}</span> }
          </div>
        </li>
      }
    </ol>
  `,
  styleUrl: './linea-tiempo-pedido.component.scss',
})
export class LineaTiempoPedidoComponent {
  readonly pedido = input.required<PedidoDto>();

  protected readonly pasos = computed<Paso[]>(() => {
    const p = this.pedido();
    const estado = p.estado;
    const indice = ORDEN.indexOf(estado === 'PAGADO' ? 'FACTURADO' : estado);
    const reservaFin = p.reservas.length ? p.reservas.reduce((a, r) => (r.fechaVencimiento < a ? r.fechaVencimiento : a), p.reservas[0].fechaVencimiento) : null;
    const reservaInicio = p.reservas[0]?.fechaReserva ?? null;
    const interrumpido = estado === 'CANCELADO' || estado === 'RESERVA_VENCIDA';
    const alcanzado = interrumpido ? (p.reservas.length ? 1 : 0) : indice;

    const estadoPaso = (i: number): EstadoPaso => {
      if (interrumpido) return i <= alcanzado ? (i === alcanzado ? 'interrumpido' : 'completo') : 'pendiente';
      if (i < alcanzado || (i === alcanzado && estado === 'ENTREGADO')) return 'completo';
      return i === alcanzado ? 'actual' : 'pendiente';
    };

    const pasos: Paso[] = [
      { clave: 'registro', titulo: 'Registrado (BORRADOR)', icono: 'edit_note', estado: estadoPaso(0), fecha: p.fecha, detalle: '' },
      {
        clave: 'reserva', titulo: 'Inventario reservado', icono: 'lock_clock', estado: estadoPaso(1), fecha: reservaInicio,
        detalle: '', vence: estado === 'RESERVADO' ? reservaFin : null,
      },
      {
        clave: 'pago', titulo: 'Pagado y facturado', icono: 'request_quote', estado: estadoPaso(2), fecha: p.pago?.fecha ?? null,
        detalle: p.pago ? `Pago simulado: ${p.pago.metodo}` : '',
      },
      { clave: 'entrega', titulo: 'Entregado', icono: 'local_shipping', estado: estadoPaso(3), fecha: null, detalle: '' },
    ];

    if (interrumpido) {
      pasos.splice(alcanzado + 1, 0, {
        clave: 'fin', titulo: estado === 'CANCELADO' ? 'Cancelado' : 'Reserva vencida', icono: estado === 'CANCELADO' ? 'block' : 'timer_off',
        estado: 'interrumpido', fecha: estado === 'RESERVA_VENCIDA' ? reservaFin : null,
        detalle: estado === 'CANCELADO' ? 'Reservas liberadas, sin descuento de stock' : 'El stock reservado se liberó',
      });
    }
    return pasos;
  });

  protected etiquetaEstado(e: EstadoPaso): string {
    return { completo: 'completado', actual: 'paso actual', pendiente: 'pendiente', interrumpido: 'interrumpido' }[e];
  }
}
