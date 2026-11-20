import { Component, input } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { MatTooltipModule } from '@angular/material/tooltip';

/**
 * Muestra las tres cantidades con etiqueta, icono y color propios.
 * El disponible lo calcula la base de datos (v_stock); aqui solo se presenta.
 */
@Component({
  selector: 'cn-cantidades-stock',
  imports: [MatIconModule, MatTooltipModule],
  template: `
    <span class="cantidades" [class.compacto]="compacto()">
      <span class="cant fisico" matTooltip="Unidades en bodega">
        <mat-icon aria-hidden="true">inventory_2</mat-icon>
        <span class="lbl">Físico</span> <strong>{{ fisico() }}</strong>
      </span>
      <span class="cant reservado" matTooltip="Comprometidas por reservas activas">
        <mat-icon aria-hidden="true">lock_clock</mat-icon>
        <span class="lbl">Reservado</span> <strong>{{ reservado() }}</strong>
      </span>
      <span class="cant disponible" [class.cero]="disponible() <= 0" matTooltip="Físico − reservado">
        <mat-icon aria-hidden="true">{{ disponible() > 0 ? 'check_circle' : 'remove_circle' }}</mat-icon>
        <span class="lbl">Disponible</span> <strong>{{ disponible() }}</strong>
      </span>
    </span>
  `,
  styles: `
    .cantidades { display: inline-flex; flex-wrap: wrap; gap: 6px; }
    .cant {
      display: inline-flex; align-items: center; gap: 4px; padding: 2px 8px; border-radius: 6px;
      font-size: 12px; border: 1px solid; background: #fff; white-space: nowrap;
    }
    mat-icon { font-size: 16px; width: 16px; height: 16px; }
    .fisico { color: var(--cn-stock-fisico); border-color: #c5d4ea; }
    .reservado { color: var(--cn-stock-reservado); border-color: #f0d38f; background: #fffaf0; }
    .disponible { color: var(--cn-stock-disponible); border-color: #b9dfc4; background: #f4fbf6; }
    .disponible.cero { color: var(--cn-error); border-color: #f3b8b3; background: var(--cn-error-fondo); }
    .compacto .lbl { position: absolute; width: 1px; height: 1px; overflow: hidden; clip: rect(0 0 0 0); }
  `,
})
export class CantidadesStockComponent {
  readonly fisico = input.required<number>();
  readonly reservado = input.required<number>();
  readonly disponible = input.required<number>();
  readonly compacto = input(false);
}
