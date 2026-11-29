import { Routes } from '@angular/router';

export default [
  { path: '', title: 'Parámetros · Comercial Nova', loadComponent: () => import('./configuracion.component').then((m) => m.ConfiguracionComponent) },
] satisfies Routes;
