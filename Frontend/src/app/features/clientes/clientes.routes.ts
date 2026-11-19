import { Routes } from '@angular/router';

export default [
  {
    path: '',
    title: 'Clientes · Comercial Nova',
    loadComponent: () => import('./clientes-lista.component').then((m) => m.ClientesListaComponent),
  },
  {
    path: ':id',
    title: 'Ficha de cliente · Comercial Nova',
    data: { breadcrumb: 'Cliente :id' },
    loadComponent: () => import('./cliente-ficha.component').then((m) => m.ClienteFichaComponent),
  },
] satisfies Routes;
