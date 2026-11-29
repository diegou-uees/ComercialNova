import { Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRouteSnapshot, NavigationEnd, Router, RouterLink } from '@angular/router';
import { filter, map, startWith } from 'rxjs';

export interface Miga {
  etiqueta: string;
  url: string;
}

/**
 * Migas de pan a partir de `data.breadcrumb` de las rutas. Admite marcadores `:param`
 * (por ejemplo "Pedido :id").
 */
export function construirMigas(raiz: ActivatedRouteSnapshot): Miga[] {
  const migas: Miga[] = [];
  let ruta: ActivatedRouteSnapshot | null = raiz;
  let url = '';
  while (ruta) {
    const segmentos = ruta.url.map((s) => s.path).filter(Boolean);
    if (segmentos.length) url += '/' + segmentos.join('/');
    const etiqueta = ruta.data?.['breadcrumb'] as string | undefined;
    if (etiqueta && ruta.routeConfig?.data?.['breadcrumb'] && (migas.length === 0 || migas[migas.length - 1].url !== url)) {
      const texto = etiqueta.replace(/:(\w+)/g, (_, p: string) => ruta?.paramMap.get(p) ?? '');
      migas.push({ etiqueta: texto, url: url || '/' });
    }
    ruta = ruta.firstChild;
  }
  return migas;
}

@Component({
  selector: 'cn-breadcrumbs',
  imports: [RouterLink],
  template: `
    @if (migas().length > 1) {
      <nav aria-label="Ruta de navegación" class="migas">
        <ol>
          @for (miga of migas(); track miga.url; let ultimo = $last) {
            <li>
              @if (ultimo) {
                <span aria-current="page">{{ miga.etiqueta }}</span>
              } @else {
                <a [routerLink]="miga.url">{{ miga.etiqueta }}</a>
              }
            </li>
          }
        </ol>
      </nav>
    }
  `,
  styles: `
    .migas ol { display: flex; flex-wrap: wrap; gap: 4px; list-style: none; margin: 0 0 8px; padding: 0; font-size: 13px; }
    .migas li:not(:last-child)::after { content: '›'; margin-left: 6px; color: var(--cn-gris-texto); }
    .migas a { color: var(--cn-azul-medio); text-decoration: none; }
    .migas a:hover { text-decoration: underline; }
    .migas span { color: var(--cn-gris-texto); }
  `,
})
export class BreadcrumbsComponent {
  private readonly router = inject(Router);

  readonly migas = toSignal(
    this.router.events.pipe(
      filter((e) => e instanceof NavigationEnd),
      startWith(null),
      map(() => construirMigas(this.router.routerState.snapshot.root)),
    ),
    { initialValue: [] as Miga[] },
  );
}
