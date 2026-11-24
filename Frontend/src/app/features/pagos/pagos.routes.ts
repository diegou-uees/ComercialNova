import { Routes } from '@angular/router';

export default [
  {
    path: '',
    title: 'Pagos · Comercial Nova',
    loadComponent: () => import('./pagos-pendientes.component').then((m) => m.PagosPendientesComponent),
  },
  {
    path: ':id',
    title: 'Confirmar pago · Comercial Nova',
    data: { breadcrumb: 'Pedido #:id' },
    loadComponent: () => import('./pago-confirmar.component').then((m) => m.PagoConfirmarComponent),
  },
] satisfies Routes;
