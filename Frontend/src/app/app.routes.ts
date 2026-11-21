import { Routes } from '@angular/router';
import { ShellComponent } from './core/layout/shell.component';

export const routes: Routes = [
  {
    path: '',
    component: ShellComponent,
    data: { breadcrumb: 'Inicio' },
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
      {
        path: 'dashboard',
        title: 'Inicio · Comercial Nova',
        loadComponent: () => import('./features/dashboard/dashboard.component').then((m) => m.DashboardComponent),
      },
      { path: 'clientes', data: { breadcrumb: 'Clientes' }, loadChildren: () => import('./features/clientes/clientes.routes') },
      { path: 'productos', data: { breadcrumb: 'Productos' }, loadChildren: () => import('./features/productos/productos.routes') },
      { path: 'inventario', data: { breadcrumb: 'Inventario' }, loadChildren: () => import('./features/inventario/inventario.routes') },
      { path: 'pedidos', data: { breadcrumb: 'Pedidos' }, loadChildren: () => import('./features/pedidos/pedidos.routes') },
      { path: 'pagos', data: { breadcrumb: 'Pagos' }, loadChildren: () => import('./features/pagos/pagos.routes') },
      { path: 'facturas', data: { breadcrumb: 'Facturación' }, loadChildren: () => import('./features/facturacion/facturacion.routes') },
      { path: 'entregas', data: { breadcrumb: 'Entregas' }, loadChildren: () => import('./features/entregas/entregas.routes') },
      {
        path: 'acceso-denegado',
        title: 'Acceso denegado · Comercial Nova',
        loadComponent: () => import('./features/errores/acceso-denegado.component').then((m) => m.AccesoDenegadoComponent),
      },
      {
        path: '**',
        title: 'Página no encontrada · Comercial Nova',
        loadComponent: () => import('./features/errores/no-encontrado.component').then((m) => m.NoEncontradoComponent),
      },
    ],
  },
];
