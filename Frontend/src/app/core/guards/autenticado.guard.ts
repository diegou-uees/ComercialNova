import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { SesionService } from '../auth/sesion.service';

/** Exige un token vigente. La validez real la decide el backend (401 => vuelve al login). */
export const autenticadoGuard: CanActivateFn = (_ruta, estado) => {
  const sesion = inject(SesionService);
  if (sesion.obtenerToken()) return true;
  return inject(Router).createUrlTree(['/login'], { queryParams: { returnUrl: estado.url } });
};

/** Evita mostrar el login a quien ya tiene sesion. */
export const invitadoGuard: CanActivateFn = () => {
  const sesion = inject(SesionService);
  return sesion.obtenerToken() ? inject(Router).createUrlTree(['/dashboard']) : true;
};
