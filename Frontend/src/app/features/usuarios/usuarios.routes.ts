import { Routes } from '@angular/router';

export default [
  { path: '', title: 'Usuarios y roles · Comercial Nova', loadComponent: () => import('./usuarios.component').then((m) => m.UsuariosComponent) },
] satisfies Routes;
