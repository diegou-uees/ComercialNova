import { BreakpointObserver, Breakpoints } from '@angular/cdk/layout';
import { Component, computed, inject, signal, DestroyRef } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatListModule } from '@angular/material/list';
import { MatMenuModule } from '@angular/material/menu';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSidenavModule } from '@angular/material/sidenav';
import { MatToolbarModule } from '@angular/material/toolbar';
import { MatTooltipModule } from '@angular/material/tooltip';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { filter, map } from 'rxjs';
import { SesionService } from '../auth/sesion.service';
import { CargaService } from '../services/carga.service';
import { BreadcrumbsComponent } from './breadcrumbs.component';
import { MENU_PRINCIPAL } from './menu';

@Component({
  selector: 'cn-shell',
  imports: [
    RouterOutlet, RouterLink, RouterLinkActive, MatSidenavModule, MatToolbarModule, MatListModule,
    MatIconModule, MatButtonModule, MatMenuModule, MatProgressBarModule, MatTooltipModule, BreadcrumbsComponent,
  ],
  templateUrl: './shell.component.html',
  styleUrl: './shell.component.scss',
})
export class ShellComponent {
  private readonly router = inject(Router);
  protected readonly sesion = inject(SesionService);
  protected readonly carga = inject(CargaService);
  protected readonly menu = computed(() => MENU_PRINCIPAL.map(item => ({...item, hijos: item.hijos?.filter(h => h.ruta !== '/inventario/movimientos' || ['ADMINISTRADOR','BODEGUERO'].includes(this.sesion.rol()))})));

  protected readonly esMovil = toSignal(
    inject(BreakpointObserver).observe([Breakpoints.XSmall, Breakpoints.Small]).pipe(map((r) => r.matches)),
    { initialValue: false },
  );

  /** En escritorio el menu se colapsa a iconos; en movil se abre como panel superpuesto. */
  protected readonly colapsado = signal(false);
  protected readonly abiertoMovil = signal(false);
  protected readonly modo = computed(() => (this.esMovil() ? 'over' : 'side'));
  protected readonly abierto = computed(() => (this.esMovil() ? this.abiertoMovil() : true));

  constructor() {
    const timer = setInterval(() => { if (!this.sesion.obtenerToken()) this.cerrarSesion(); }, 1000);
    inject(DestroyRef).onDestroy(() => clearInterval(timer));
    this.router.events.pipe(filter((e) => e instanceof NavigationEnd)).subscribe(() => this.abiertoMovil.set(false));
  }

  protected alternarMenu(): void {
    if (this.esMovil()) this.abiertoMovil.update((v) => !v);
    else this.colapsado.update((v) => !v);
  }

  protected cerrarSesion(): void {
    this.sesion.cerrar();
    void this.router.navigate(['/login']);
  }
}
