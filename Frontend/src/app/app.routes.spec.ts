import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { routes } from './app.routes';
import { SesionService } from './core/auth/sesion.service';
import { construirMigas } from './core/layout/breadcrumbs.component';

describe('Navegación y rutas (12)', () => {
  const token = ['e30', btoa(JSON.stringify({ sub: '2', exp: Math.floor(Date.now() / 1000) + 3600 })).replace(/=+$/, ''), 'x'].join('.');

  beforeEach(() => {
    sessionStorage.clear();
    TestBed.configureTestingModule({ providers: [provideRouter(routes), provideHttpClient(), provideHttpClientTesting()] });
  });

  afterEach(() => sessionStorage.clear());

  it('sin sesión redirige al login conservando la URL de retorno', async () => {
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/pedidos/5');
    expect(TestBed.inject(Router).url).toBe('/login?returnUrl=%2Fpedidos%2F5');
  });

  it('con sesión carga módulos perezosos y una ruta desconocida muestra "Página no encontrada"', async () => {
    TestBed.inject(SesionService).establecer(token);
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/ruta-inexistente');
    expect(harness.routeNativeElement?.textContent).toContain('Página no encontrada');

    await harness.navigateByUrl('/inventario');
    expect(TestBed.inject(Router).url).toBe('/inventario/existencias');
    TestBed.inject(HttpTestingController).match(() => true).forEach((r) => r.flush([]));
  });

  it('con sesión el login redirige al inicio', async () => {
    TestBed.inject(SesionService).establecer(token);
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/login');
    expect(TestBed.inject(Router).url).toBe('/dashboard');
    TestBed.inject(HttpTestingController).match(() => true);
  });

  it('todas las pantallas requeridas tienen ruta', () => {
    const hijos = routes.find((r) => r.path === '')!.children!.map((r) => r.path);
    for (const ruta of ['dashboard', 'clientes', 'productos', 'inventario', 'pedidos', 'pagos', 'facturas', 'entregas', 'admin']) {
      expect(hijos).toContain(ruta);
    }
  });
});

@Component({ template: '' })
class VacioComponent {}

describe('Migas de pan', () => {
  it('construye migas con parámetros de ruta', async () => {
    TestBed.configureTestingModule({
      providers: [provideRouter([
        { path: '', data: { breadcrumb: 'Inicio' }, children: [
          { path: 'pedidos', data: { breadcrumb: 'Pedidos' }, children: [
            { path: ':id', data: { breadcrumb: 'Pedido #:id' }, component: VacioComponent },
          ] },
        ] },
      ])],
    });
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/pedidos/12');
    const raiz: ActivatedRouteSnapshot = TestBed.inject(Router).routerState.snapshot.root;
    expect(construirMigas(raiz).map((m) => m.etiqueta)).toEqual(['Inicio', 'Pedidos', 'Pedido #12']);
    expect(construirMigas(raiz).at(-1)?.url).toBe('/pedidos/12');
  });
});
