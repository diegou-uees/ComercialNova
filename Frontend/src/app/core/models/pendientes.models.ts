/**
 * INTERFACES PROVISIONALES.
 * Los endpoints correspondientes NO existen en el backend actual (ver docs/CONTRATO_API.md).
 * Ningun servicio las consume todavia; sirven para preparar las pantallas y deben ajustarse
 * al contrato real cuando el backend los implemente.
 */

/** Provisional: GET /api/sesion (pendiente). */
export interface SesionUsuarioProvisional {
  usuarioId: number;
  nombre: string;
  correo: string;
  rol: string;
}

/** Provisional: GET /api/usuarios (pendiente). Refleja columnas de nova.usuario sin clave_hash. */
export interface UsuarioProvisional {
  usuarioId: number;
  nombre: string;
  correo: string;
  rol: string;
  activo: boolean;
  creadoEn: string;
}

/** Provisional: GET /api/roles (pendiente). Columnas de nova.rol. */
export interface RolProvisional {
  rolId: number;
  nombre: string;
  descripcion: string | null;
}

/** Provisional: GET /api/parametros (pendiente). Columnas de nova.parametro. */
export interface ParametroProvisional {
  clave: string;
  valor: string;
  descripcion: string | null;
}

export interface DependenciaPendiente {
  funcionalidad: string;
  endpointSugerido: string;
  detalle: string;
}

export const DEPENDENCIAS_PENDIENTES: Record<string, DependenciaPendiente> = {
  login: {
    funcionalidad: 'Inicio de sesion',
    endpointSugerido: 'POST /api/auth/login',
    detalle: 'La API valida JWT pero no los emite. Las contrasenas de nova.usuario son marcadores no validos.',
  },
  sesion: {
    funcionalidad: 'Nombre y rol del usuario autenticado',
    endpointSugerido: 'GET /api/sesion',
    detalle: 'Sin este endpoint solo se conoce el identificador (claim sub) del token.',
  },
  usuarios: {
    funcionalidad: 'Consulta de usuarios y roles',
    endpointSugerido: 'GET /api/usuarios, GET /api/roles',
    detalle: 'Las operaciones administrativas deben autorizarse en el backend.',
  },
  parametros: {
    funcionalidad: 'Consulta y modificacion de parametros (RESERVA_MINUTOS)',
    endpointSugerido: 'GET /api/parametros, PUT /api/parametros/{clave}',
    detalle: 'La modificacion requiere un endpoint autorizado para ADMINISTRADOR.',
  },
  reservas: {
    funcionalidad: 'Listado global de reservas',
    endpointSugerido: 'GET /api/inventario/reservas',
    detalle: 'Mientras no exista, la vista se compone consultando el detalle de cada pedido.',
  },
  dashboard: {
    funcionalidad: 'Indicadores agregados',
    endpointSugerido: 'GET /api/dashboard/resumen',
    detalle: 'Los indicadores se calculan con listados paginados y un tope de paginas.',
  },
};
