import { Routes } from '@angular/router';

export default [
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
] satisfies Routes;
