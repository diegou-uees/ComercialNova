import { HttpErrorResponse } from '@angular/common/http';
import { ProblemaApi } from '../models/api.models';

/**
 * Error normalizado de la API. `mensaje` es seguro para mostrar: nunca contiene trazas ni SQL.
 */
export class ErrorApi extends Error {
  constructor(
    readonly status: number,
    readonly codigo: string,
    readonly mensaje: string,
    readonly problema: ProblemaApi | null,
  ) {
    super(mensaje);
    this.name = 'ErrorApi';
  }

  get erroresValidacion(): Record<string, string[]> {
    return this.problema?.errors ?? {};
  }

  get traceId(): string | undefined {
    return this.problema?.traceId;
  }
}

const MENSAJES_POR_CODIGO: Record<string, string> = {
  STOCK_INSUFICIENTE: 'No hay stock suficiente para confirmar la reserva. No se reservó ningún producto.',
  ESTADO_INVALIDO: 'La operación no corresponde al estado actual del pedido.',
  RESERVA_NO_VIGENTE: 'La reserva del pedido está vencida o incompleta. No se registró el pago.',
  RESERVA_NO_RENOVABLE: 'Este pedido tuvo una reserva vencida y no puede reservarse de nuevo. Cancélelo y registre un pedido nuevo.',
  SIN_RESERVA_ACTIVA: 'El pedido no tiene reservas activas para entregar.',
  RESERVA_ACTIVA_EXISTENTE: 'El pedido ya tiene reservas activas.',
  PEDIDO_SIN_PRODUCTOS: 'El pedido no tiene productos.',
  PRODUCTO_INACTIVO: 'Uno o más productos dejaron de estar activos mientras se registraba el pedido.',
  DATOS_INACTIVOS: 'El cliente, la bodega o el usuario dejaron de estar activos.',
  VERSION_DESACTUALIZADA: 'Otro usuario guardó cambios en este registro mientras usted lo editaba. Sus cambios no se guardaron.',
  CONCURRENCIA: 'Otra operación modificó los mismos datos al mismo tiempo. Actualice y vuelva a intentarlo.',
  DUPLICADO: 'El registro ya existe.',
};

const MENSAJES_POR_STATUS: Record<number, string> = {
  0: 'No se pudo conectar con el servidor. Verifique la red o que la API esté en ejecución.',
  400: 'Los datos enviados no son válidos.',
  401: 'Su sesión no es válida o expiró. Inicie sesión nuevamente.',
  403: 'Su usuario no tiene permiso para realizar esta operación.',
  404: 'El registro solicitado no existe.',
  409: 'La operación entra en conflicto con el estado actual de los datos.',
  500: 'Ocurrió un error interno en el servidor.',
  503: 'El servicio no está disponible en este momento. Intente más tarde.',
};

/** Convierte cualquier error HTTP en ErrorApi con un mensaje comprensible. */
export function aErrorApi(error: unknown): ErrorApi {
  if (error instanceof ErrorApi) return error;
  if (!(error instanceof HttpErrorResponse)) {
    return new ErrorApi(-1, 'ERROR_CLIENTE', 'Ocurrió un error inesperado en la aplicación.', null);
  }

  const problema = esProblema(error.error) ? (error.error as ProblemaApi) : null;
  const status = error.status;
  const codigo = problema?.codigo ?? codigoPorStatus(status);

  let mensaje: string;
  if (status >= 500 || status === 0) {
    // Los 5xx nunca muestran el detalle tecnico, aunque el servidor lo enviara.
    mensaje = MENSAJES_POR_STATUS[status] ?? MENSAJES_POR_STATUS[500];
  } else if (codigo === 'STOCK_INSUFICIENTE' && problema?.detail) {
    mensaje = problema.detail;
  } else if (status === 409 || status === 404 || status === 400) {
    // El backend redacta estos mensajes para el usuario final (sin SQL ni datos internos).
    mensaje = problema?.detail ?? MENSAJES_POR_CODIGO[codigo] ?? MENSAJES_POR_STATUS[status];
  } else {
    mensaje = MENSAJES_POR_CODIGO[codigo] ?? MENSAJES_POR_STATUS[status] ?? 'La solicitud no pudo completarse.';
  }

  return new ErrorApi(status, codigo, mensaje, problema);
}

export function mensajeCodigo(codigo: string): string | undefined {
  return MENSAJES_POR_CODIGO[codigo];
}

function codigoPorStatus(status: number): string {
  switch (status) {
    case 0: return 'SIN_CONEXION';
    case 400: return 'VALIDACION';
    case 401: return 'NO_AUTENTICADO';
    case 403: return 'ACCESO_DENEGADO';
    case 404: return 'NO_ENCONTRADO';
    case 409: return 'CONFLICTO';
    case 503: return 'SERVICIO_NO_DISPONIBLE';
    default: return status >= 500 ? 'ERROR_INTERNO' : 'ERROR_HTTP';
  }
}

function esProblema(cuerpo: unknown): boolean {
  return typeof cuerpo === 'object' && cuerpo !== null && ('status' in cuerpo || 'title' in cuerpo || 'codigo' in cuerpo);
}
