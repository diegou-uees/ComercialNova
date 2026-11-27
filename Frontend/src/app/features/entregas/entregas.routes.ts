import { Routes } from '@angular/router';

export default [
  {
    path: '',
    title: 'Entregas · Comercial Nova',
    loadComponent: () => import('./entregas.component').then((m) => m.EntregasComponent),
  },
] satisfies Routes;
