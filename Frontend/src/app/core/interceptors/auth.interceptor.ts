import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { SesionService } from '../auth/sesion.service';
import { esUrlApi } from '../services/api-url';

/** Adjunta el token Bearer solo a solicitudes dirigidas a la API. */
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  if (!esUrlApi(req.url) || req.headers.has('Authorization')) return next(req);
  const token = inject(SesionService).obtenerToken();
  return next(token ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : req);
};
