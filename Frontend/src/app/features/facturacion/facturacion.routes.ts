import { Routes } from '@angular/router';

export default [
  {
    path: '',
    title: 'Facturación · Comercial Nova',
    loadComponent: () => import('./factura-buscar.component').then((m) => m.FacturaBuscarComponent),
  },
  {
    path: 'pedido/:pedidoId',
    title: 'Factura · Comercial Nova',
    data: { breadcrumb: 'Factura del pedido #:pedidoId' },
    loadComponent: () => import('./factura-detalle.component').then((m) => m.FacturaDetalleComponent),
  },
  {
    path: ':id',
    title: 'Factura · Comercial Nova',
    data: { breadcrumb: 'Factura :id' },
    loadComponent: () => import('./factura-detalle.component').then((m) => m.FacturaDetalleComponent),
  },
] satisfies Routes;
