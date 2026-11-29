import { Injectable, computed, signal } from '@angular/core';
import { jwtExpirado, leerPayloadJwt } from './jwt';

const CLAVE_ALMACEN = 'cn.token';

/**
 * Estado de la sesion en el navegador. El token se guarda en sessionStorage (se borra al cerrar la pestana).
 * El nombre y el rol no se conocen: la API no expone GET /api/sesion (dependencia pendiente).
 */
@Injectable({ providedIn: 'root' })
export class SesionService {
  private readonly token = signal<string | null>(this.leerAlmacen());

  readonly payload = computed(() => {
    const t = this.token();
    return t ? leerPayloadJwt(t) : null;
  });

  readonly autenticado = computed(() => {
    const p = this.payload();
    return p !== null && !jwtExpirado(p);
  });

  readonly usuarioId = computed(() => {
    const sub = this.payload()?.sub;
    const id = sub ? Number(sub) : NaN;
    return Number.isInteger(id) && id > 0 ? id : null;
  });

  readonly nombreVisible = computed(() => {
    const nombre = this.payload()?.['nombre'];
    if (typeof nombre === 'string') return nombre;
    const id = this.usuarioId();
    return id ? `Usuario #${id}` : 'Usuario';
  });

  readonly rol = computed(() => String(this.payload()?.['rol'] ?? ''));

  readonly expiraEn = computed(() => {
    const exp = this.payload()?.exp;
    return typeof exp === 'number' ? new Date(exp * 1000) : null;
  });

  obtenerToken(): string | null {
    const p = this.payload();
    return p && !jwtExpirado(p) ? this.token() : null;
  }

  /** Guarda un token ya verificado contra la API. */
  establecer(token: string): void {
    this.token.set(token);
    try {
      sessionStorage.setItem(CLAVE_ALMACEN, token);
    } catch {
      // almacenamiento no disponible: la sesion vive solo en memoria
    }
  }

  cerrar(): void {
    this.token.set(null);
    try {
      sessionStorage.removeItem(CLAVE_ALMACEN);
    } catch {
      /* sin almacenamiento */
    }
  }

  private leerAlmacen(): string | null {
    try {
      return sessionStorage.getItem(CLAVE_ALMACEN);
    } catch {
      return null;
    }
  }
}
