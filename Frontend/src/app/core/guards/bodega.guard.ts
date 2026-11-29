import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { HttpClient } from '@angular/common/http';
import { catchError, map, of } from 'rxjs';
import { urlApi } from '../services/api-url';
export const bodegaGuard: CanActivateFn = () => {
 const router=inject(Router);
 return inject(HttpClient).get<{rol:string}>(urlApi('/api/auth/me')).pipe(map(u=>['ADMINISTRADOR','BODEGUERO'].includes(u.rol)?true:router.createUrlTree(['/acceso-denegado'])),catchError(()=>of(router.createUrlTree(['/acceso-denegado']))));
};
