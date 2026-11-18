import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { SesionService } from '../auth/sesion.service';
import { SIN_NOTIFICACION_GLOBAL, VERIFICACION_TOKEN } from '../services/contexto-http';
import { aErrorApi } from '../services/error-api';
import { NotificacionService } from '../services/notificacion.service';

/**
 * Normaliza errores a ErrorApi y aplica el tratamiento comun:
 * - 401: cierra la sesion y vuelve al login (salvo verificacion de token).
 * - 0, 403, 5xx: notificacion global con mensaje comprensible, sin detalles tecnicos.
 * - 400, 404, 409: los resuelve cada pantalla (mensajes de negocio y detalle de stock).
 * Nunca reintenta: un POST de reserva, pago o entrega no se repite automaticamente.
 */
export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const sesion = inject(SesionService);
  const router = inject(Router);
  const notificacion = inject(NotificacionService);

  return next(req).pipe(
    catchError((respuesta: unknown) => {
      const error = aErrorApi(respuesta);
      const verificando = req.context.get(VERIFICACION_TOKEN);
      const silencioso = req.context.get(SIN_NOTIFICACION_GLOBAL);

      if (error.status === 401 && !verificando) {
        sesion.cerrar();
        notificacion.advertencia(error.mensaje);
        void router.navigate(['/login'], { queryParams: { returnUrl: router.url } });
      } else if (!verificando && (error.status === 0 || error.status === 403 || error.status >= 500)) {
        const traza = error.status >= 500 && error.traceId ? ` (referencia ${error.traceId})` : '';
        notificacion.error(error.mensaje + traza);
      } else if (!silencioso && !verificando && error.status >= 400 && ![400, 404, 409].includes(error.status)) {
        notificacion.error(error.mensaje);
      }

      return throwError(() => error);
    }),
  );
};
