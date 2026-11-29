export interface ElementoMenu {
  etiqueta: string;
  icono: string;
  ruta: string;
  hijos?: ElementoMenu[];
}

export const MENU_PRINCIPAL: ElementoMenu[] = [
  { etiqueta: 'Inicio', icono: 'dashboard', ruta: '/dashboard' },
  { etiqueta: 'Pedidos', icono: 'receipt_long', ruta: '/pedidos' },
  { etiqueta: 'Pagos', icono: 'payments', ruta: '/pagos' },
  { etiqueta: 'Facturación', icono: 'request_quote', ruta: '/facturas' },
  { etiqueta: 'Entregas', icono: 'local_shipping', ruta: '/entregas' },
  { etiqueta: 'Clientes', icono: 'groups', ruta: '/clientes' },
  { etiqueta: 'Productos', icono: 'devices', ruta: '/productos' },
  {
    etiqueta: 'Inventario',
    icono: 'inventory_2',
    ruta: '/inventario',
    hijos: [
      { etiqueta: 'Existencias', icono: 'warehouse', ruta: '/inventario/existencias' },
      { etiqueta: 'Reservas', icono: 'lock_clock', ruta: '/inventario/reservas' },
      { etiqueta: 'Movimientos', icono: 'add_box', ruta: '/inventario/movimientos' },
      { etiqueta: 'Kardex', icono: 'swap_vert', ruta: '/inventario/kardex' },
    ],
  },
  {
    etiqueta: 'Administración',
    icono: 'admin_panel_settings',
    ruta: '/admin',
    hijos: [
      { etiqueta: 'Usuarios y roles', icono: 'manage_accounts', ruta: '/admin/usuarios' },
      { etiqueta: 'Parámetros', icono: 'tune', ruta: '/admin/configuracion' },
    ],
  },
];
