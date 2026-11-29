import { administradorGuard, parametrosResolver } from './core/guards/administracion.guard';
import { Routes } from '@angular/router';
import { autenticadoGuard, invitadoGuard } from './core/guards/autenticado.guard';
import { ShellComponent } from './core/layout/shell.component';

export const routes: Routes = [
  {
    path: 'login',
    canActivate: [invitadoGuard],
    title: 'Iniciar sesión · Comercial Nova',
    loadComponent: () => import('./core/auth/login.component').then((m) => m.LoginComponent),
  },
  {
    path: '',
    component: ShellComponent,
    canActivate: [autenticadoGuard],
    resolve: { parametros: parametrosResolver },
    data: { breadcrumb: 'Inicio' },
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
      { path: 'cambiar-clave', loadComponent: () => import('./core/auth/cambiar-clave.component').then(m => m.CambiarClaveComponent) },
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
        path: 'admin',
        canActivate: [administradorGuard],
        data: { breadcrumb: 'Administración' },
        children: [
          { path: '', pathMatch: 'full', redirectTo: 'usuarios' },
          { path: 'usuarios', data: { breadcrumb: 'Usuarios y roles' }, loadChildren: () => import('./features/usuarios/usuarios.routes') },
          { path: 'configuracion', data: { breadcrumb: 'Parámetros' }, loadChildren: () => import('./features/configuracion/configuracion.routes') },
        ],
      },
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
