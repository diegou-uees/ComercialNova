import { HttpClient, HttpContext } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { urlApi } from '../services/api-url';
import { VERIFICACION_TOKEN, SIN_NOTIFICACION_GLOBAL } from '../services/contexto-http';
export interface LoginRespuesta { token: string; expiraEn: string; usuario: { usuarioId: number; nombreUsuario: string; nombre: string; correo: string; rol: string }; }
@Injectable({ providedIn: 'root' })
export class AuthApiService {
  private readonly http = inject(HttpClient);
  iniciarSesion(usuario: string, clave: string) {
    return this.http.post<LoginRespuesta>(urlApi('/api/auth/login'), { usuario, clave }, { context: new HttpContext().set(VERIFICACION_TOKEN,true).set(SIN_NOTIFICACION_GLOBAL,true) });
  }
  cambiarClave(claveActual: string, claveNueva: string) {
    return this.http.post<void>(urlApi('/api/auth/cambiar-clave'), { claveActual, claveNueva }, { context: new HttpContext().set(SIN_NOTIFICACION_GLOBAL,true) });
  }
}
