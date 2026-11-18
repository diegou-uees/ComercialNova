import { HttpContext, HttpContextToken } from '@angular/common/http';

/** El componente maneja el error y no se muestra notificacion global (ademas de 0/401/403/5xx). */
export const SIN_NOTIFICACION_GLOBAL = new HttpContextToken<boolean>(() => false);

/** No mostrar la barra de carga global (consultas en segundo plano). */
export const SIN_INDICADOR_CARGA = new HttpContextToken<boolean>(() => false);

/** Verificacion del token de desarrollo: un 401 no debe redirigir al login. */
export const VERIFICACION_TOKEN = new HttpContextToken<boolean>(() => false);

export function contextoSilencioso(): HttpContext {
  return new HttpContext().set(SIN_NOTIFICACION_GLOBAL, true);
}
