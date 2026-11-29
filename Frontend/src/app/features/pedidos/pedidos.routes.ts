import { Routes } from '@angular/router';

export default [
  {
    path: '',
    title: 'Pedidos · Comercial Nova',
    loadComponent: () => import('./pedidos-lista.component').then((m) => m.PedidosListaComponent),
  },
  {
    path: 'nuevo',
    title: 'Registrar pedido · Comercial Nova',
    data: { breadcrumb: 'Registrar pedido' },
    loadComponent: () => import('./pedido-nuevo.component').then((m) => m.PedidoNuevoComponent),
  },
  {
    path: ':id',
    title: 'Detalle de pedido · Comercial Nova',
    data: { breadcrumb: 'Pedido #:id' },
    loadComponent: () => import('./pedido-detalle.component').then((m) => m.PedidoDetalleComponent),
  },
] satisfies Routes;
