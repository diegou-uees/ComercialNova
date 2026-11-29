import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { EnvironmentProviders, LOCALE_ID, Provider } from '@angular/core';
import { registerLocaleData } from '@angular/common';
import localeEsEc from '@angular/common/locales/es-EC';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { errorInterceptor } from '../core/interceptors/error.interceptor';
import { ConfirmacionService } from '../core/services/confirmacion.service';
import { NotificacionService } from '../core/services/notificacion.service';

registerLocaleData(localeEsEc);

export class NotificacionFalsa {
  readonly mensajes: { tipo: string; texto: string }[] = [];
  exito(texto: string): void { this.mensajes.push({ tipo: 'exito', texto }); }
  advertencia(texto: string): void { this.mensajes.push({ tipo: 'advertencia', texto }); }
  error(texto: string): void { this.mensajes.push({ tipo: 'error', texto }); }
}

export class ConfirmacionFalsa {
  respuesta = true;
  llamadas = 0;
  confirmar() {
    this.llamadas++;
    return of(this.respuesta);
  }
}

/** HttpClient de prueba con el interceptor de errores real (los componentes reciben ErrorApi). */
export function proveedoresComunes(): (Provider | EnvironmentProviders)[] {
  return [
    provideHttpClient(withInterceptors([errorInterceptor])),
    provideHttpClientTesting(),
    provideRouter([]),
    { provide: LOCALE_ID, useValue: 'es-EC' },
    { provide: NotificacionService, useClass: NotificacionFalsa },
    { provide: ConfirmacionService, useClass: ConfirmacionFalsa },
  ];
}

export function texto(elemento: HTMLElement): string {
  return (elemento.textContent ?? '').replace(/\s+/g, ' ').trim();
}
