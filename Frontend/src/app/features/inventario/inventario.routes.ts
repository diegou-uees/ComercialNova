import { bodegaGuard } from '../../core/guards/bodega.guard';
import { Routes } from '@angular/router';

export default [
  { path: 'movimientos', canActivate: [bodegaGuard], title: 'Movimientos de inventario · Comercial Nova', data: { breadcrumb: 'Movimientos de inventario' }, loadComponent: () => import('./movimiento-manual.component').then(m=>m.MovimientoManualComponent) },
  { path: '', pathMatch: 'full', redirectTo: 'existencias' },
  {
    path: 'existencias',
    title: 'Existencias · Comercial Nova',
    data: { breadcrumb: 'Existencias' },
    loadComponent: () => import('./existencias.component').then((m) => m.ExistenciasComponent),
  },
  {
    path: 'reservas',
    title: 'Reservas de inventario · Comercial Nova',
    data: { breadcrumb: 'Reservas' },
    loadComponent: () => import('./reservas.component').then((m) => m.ReservasComponent),
  },
  {
    path: 'kardex',
    title: 'Kardex · Comercial Nova',
    data: { breadcrumb: 'Kardex' },
    loadComponent: () => import('./kardex.component').then((m) => m.KardexComponent),
  },
] satisfies Routes;
