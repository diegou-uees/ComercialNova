import { Component, input, output } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { ErrorApi } from '../../../core/services/error-api';

/** Error en linea para cargas fallidas. Solo muestra mensajes seguros (ErrorApi.mensaje). */
@Component({
  selector: 'cn-panel-error',
  imports: [MatIconModule, MatButtonModule],
  template: `
    <div class="cn-aviso" [class]="'cn-aviso ' + (error().status === 403 ? 'cn-aviso--advertencia' : 'cn-aviso--error')" role="alert">
      <mat-icon aria-hidden="true">{{ error().status === 403 ? 'lock' : 'error' }}</mat-icon>
      <div class="cuerpo">
        <p><strong>{{ titulo() }}</strong></p>
        <p>{{ error().mensaje }}</p>
        @if (error().traceId && error().status >= 500) {
          <p class="cn-nota">Referencia para soporte: {{ error().traceId }}</p>
        }
      </div>
      @if (reintentable()) {
        <button mat-stroked-button type="button" (click)="reintentar.emit()">Reintentar</button>
      }
    </div>
  `,
  styles: `.cuerpo { flex: 1; display: flex; flex-direction: column; gap: 2px; }`,
})
export class PanelErrorComponent {
  readonly error = input.required<ErrorApi>();
  readonly titulo = input('No se pudo completar la consulta');
  readonly reintentable = input(true);
  readonly reintentar = output<void>();
}
