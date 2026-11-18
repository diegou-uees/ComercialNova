import { HttpParams } from '@angular/common/http';
import { environment } from '../../../environments/environment';

/** URL absoluta (o relativa a la misma origen) de un recurso de la API. */
export function urlApi(ruta: string): string {
  return `${environment.apiUrl}${ruta}`;
}

/** Indica si una URL pertenece a la API (para adjuntar el token solo a ella). */
export function esUrlApi(url: string): boolean {
  const base = environment.apiUrl;
  const relativa = url.startsWith('/api/') || url === '/health';
  return base ? url.startsWith(`${base}/api/`) || url === `${base}/health` : relativa;
}

/** Convierte un filtro en HttpParams omitiendo null, undefined y cadenas vacias. */
export function aParametros(filtro: object | null | undefined): HttpParams {
  let params = new HttpParams();
  if (!filtro) return params;
  for (const [clave, valor] of Object.entries(filtro)) {
    if (valor === null || valor === undefined) continue;
    const texto = typeof valor === 'string' ? valor.trim() : String(valor);
    if (texto === '') continue;
    params = params.set(clave, texto);
  }
  return params;
}
