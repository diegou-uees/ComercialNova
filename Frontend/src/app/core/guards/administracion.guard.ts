import { inject } from '@angular/core';
import { CanActivateFn, ResolveFn, Router } from '@angular/router';
import { HttpClient } from '@angular/common/http';
import { catchError, map, of } from 'rxjs';
import { urlApi } from '../services/api-url';
import { ParametrosOperativosService } from '../services/parametros-operativos.service';
export const administradorGuard:CanActivateFn=()=>{const router=inject(Router);return inject(HttpClient).get<{rol:string}>(urlApi('/api/auth/me')).pipe(map(u=>u.rol==='ADMINISTRADOR'?true:router.createUrlTree(['/acceso-denegado'])),catchError(()=>of(router.createUrlTree(['/acceso-denegado']))));};
export const parametrosResolver:ResolveFn<boolean>=()=>inject(ParametrosOperativosService).cargar().pipe(map(()=>true),catchError(()=>of(false)));
