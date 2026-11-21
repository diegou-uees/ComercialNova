import { Component, input, output } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { ErrorApi } from '../../../core/services/error-api';

/**
 * Resultado de una reserva rechazada por falta de stock (409 STOCK_INSUFICIENTE).
 * El backend informa el primer producto que fallo y su disponible despues del rollback.
 */
@Component({
  selector: 'cn-problema-stock',
  imports: [MatIconModule, MatButtonModule],
  template: `
    <section class="cn-aviso cn-aviso--error problema" role="alert" aria-labelledby="titulo-problema-stock">
      <mat-icon aria-hidden="true">inventory</mat-icon>
      <div class="cuerpo">
        <h3 id="titulo-problema-stock">Reserva rechazada: stock insuficiente</h3>
        <p>{{ error().mensaje }}</p>
        @if (error().problema?.producto; as p) {
          <table class="detalle">
            <caption class="sr-only">Producto sin stock suficiente</caption>
            <thead><tr><th scope="col">Producto</th><th scope="col" class="cn-numero">Solicitado</th><th scope="col" class="cn-numero">Disponible ahora</th></tr></thead>
            <tbody>
              <tr>
                <td><strong>{{ p.sku ?? ('Producto ' + p.productoId) }}</strong> {{ p.nombre }}</td>
                <td class="cn-numero">{{ p.cantidadSolicitada ?? '—' }}</td>
                <td class="cn-numero">{{ p.cantidadDisponible ?? '—' }}</td>
              </tr>
            </tbody>
          </table>
          <p class="cn-nota">El servidor informa el primer producto sin stock. El pedido no se modificó y no puede pagarse sin una reserva confirmada.</p>
        }
        <div class="cn-fila acciones">
          <button mat-stroked-button type="button" (click)="nuevoPedido.emit()">
            <mat-icon>content_copy</mat-icon> Crear pedido nuevo con estas líneas
          </button>
          <button mat-button type="button" (click)="cancelarPedido.emit()">Cancelar este pedido</button>
        </div>
      </div>
    </section>
  `,
  styles: `
    .problema { align-items: flex-start; }
    .cuerpo { flex: 1; display: flex; flex-direction: column; gap: 8px; color: var(--cn-texto); }
    h3 { margin: 0; font-size: 15px; color: var(--cn-error); }
    .detalle { border-collapse: collapse; background: #fff; border-radius: 6px; width: 100%; max-width: 560px; }
    .detalle th, .detalle td { padding: 6px 10px; border-bottom: 1px solid var(--cn-gris-borde); text-align: left; }
    .acciones { margin-top: 4px; }
  `,
})
export class ProblemaStockComponent {
  readonly error = input.required<ErrorApi>();
  readonly nuevoPedido = output<void>();
  readonly cancelarPedido = output<void>();
}
