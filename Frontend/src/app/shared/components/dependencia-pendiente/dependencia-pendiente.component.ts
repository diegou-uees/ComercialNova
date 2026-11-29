import { Component, input } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { DependenciaPendiente } from '../../../core/models/pendientes.models';

/** Indica de forma explicita que una funcion depende de un endpoint que el backend aun no tiene. */
@Component({
  selector: 'cn-dependencia-pendiente',
  imports: [MatIconModule],
  template: `
    <div class="cn-aviso cn-aviso--advertencia" role="note">
      <mat-icon aria-hidden="true">construction</mat-icon>
      <div>
        <p><strong>Dependencia pendiente: {{ dependencia().funcionalidad }}</strong></p>
        <p>{{ dependencia().detalle }}</p>
        <p class="endpoint">Endpoint requerido: <code>{{ dependencia().endpointSugerido }}</code></p>
      </div>
    </div>
  `,
  styles: `.endpoint { margin-top: 4px !important; font-size: 13px; } code { background: rgba(0,0,0,.06); padding: 1px 4px; border-radius: 4px; }`,
})
export class DependenciaPendienteComponent {
  readonly dependencia = input.required<DependenciaPendiente>();
}
