import { Component, input } from '@angular/core';

@Component({
  selector: 'cn-encabezado-pagina',
  template: `
    <header class="encabezado">
      <div>
        <h1>{{ titulo() }}</h1>
        @if (subtitulo()) { <p>{{ subtitulo() }}</p> }
      </div>
      <div class="acciones no-imprimir"><ng-content /></div>
    </header>
  `,
  styles: `
    .encabezado { display: flex; flex-wrap: wrap; gap: 12px; align-items: flex-end; justify-content: space-between; }
    h1 { margin: 0; font-size: 22px; font-weight: 500; color: var(--cn-azul); }
    p { margin: 4px 0 0; color: var(--cn-gris-texto); }
    .acciones { display: flex; flex-wrap: wrap; gap: 8px; }
  `,
})
export class EncabezadoPaginaComponent {
  readonly titulo = input.required<string>();
  readonly subtitulo = input<string>();
}
