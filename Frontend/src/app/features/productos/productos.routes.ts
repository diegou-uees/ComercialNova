import { Routes } from '@angular/router';

export default [
  {
    path: '',
    title: 'Productos · Comercial Nova',
    loadComponent: () => import('./catalogo.component').then((m) => m.CatalogoComponent),
  },
  {
    path: ':id',
    title: 'Ficha de producto · Comercial Nova',
    data: { breadcrumb: 'Producto :id' },
    loadComponent: () => import('./producto-ficha.component').then((m) => m.ProductoFichaComponent),
  },
] satisfies Routes;
