import { Component, input } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';

@Component({
  selector: 'cn-estado-vacio',
  imports: [MatIconModule],
  template: `
    <div class="vacio" role="status">
      <mat-icon aria-hidden="true">{{ icono() }}</mat-icon>
      <p>{{ mensaje() }}</p>
      <ng-content />
    </div>
  `,
  styles: `
    .vacio { display: flex; flex-direction: column; align-items: center; gap: 6px; padding: 28px 12px; color: var(--cn-gris-texto); text-align: center; }
    mat-icon { font-size: 36px; width: 36px; height: 36px; opacity: .7; }
    p { margin: 0; }
  `,
})
export class EstadoVacioComponent {
  readonly mensaje = input('No hay registros para mostrar.');
  readonly icono = input('inbox');
}
