import { Component, computed, input } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { MatTooltipModule } from '@angular/material/tooltip';
import { presentacionMovimiento, presentacionPedido, presentacionReserva } from '../../estados';

/** Insignia de estado. Muestra icono + texto (no depende solo del color, WCAG 1.4.1). */
@Component({
  selector: 'cn-estado-chip',
  imports: [MatIconModule, MatTooltipModule],
  template: `
    <span class="chip" [class]="'chip chip--' + presentacion().tono" [matTooltip]="presentacion().descripcion"
          [attr.aria-label]="'Estado: ' + presentacion().etiqueta + ' (' + estado() + ')'">
      <mat-icon aria-hidden="true">{{ presentacion().icono }}</mat-icon>
      <span>{{ presentacion().etiqueta }}</span>
    </span>
  `,
  styles: `
    .chip {
      display: inline-flex; align-items: center; gap: 4px; padding: 2px 10px 2px 6px; border-radius: 14px;
      font-size: 12px; font-weight: 500; white-space: nowrap; border: 1px solid transparent; line-height: 20px;
    }
    mat-icon { font-size: 16px; width: 16px; height: 16px; }
    .chip--exito { background: var(--cn-exito-fondo); color: var(--cn-exito); border-color: #b9dfc4; }
    .chip--advertencia { background: var(--cn-advertencia-fondo); color: var(--cn-advertencia); border-color: #f0d38f; }
    .chip--error { background: var(--cn-error-fondo); color: var(--cn-error); border-color: #f3b8b3; }
    .chip--info { background: var(--cn-info-fondo); color: var(--cn-info); border-color: #c5d4ea; }
    .chip--neutro { background: #eef0f3; color: #3d4652; border-color: var(--cn-gris-borde); }
  `,
})
export class EstadoChipComponent {
  readonly estado = input.required<string>();
  readonly tipo = input<'pedido' | 'reserva' | 'movimiento'>('pedido');

  protected readonly presentacion = computed(() => {
    switch (this.tipo()) {
      case 'reserva': return presentacionReserva(this.estado());
      case 'movimiento': return presentacionMovimiento(this.estado());
      default: return presentacionPedido(this.estado());
    }
  });
}
