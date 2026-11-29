/**
 * Lectura del payload de un JWT para fines de presentacion (sub, exp).
 * NO valida la firma: la validacion la hace el backend en cada solicitud.
 */
export interface PayloadJwt {
  sub?: string;
  exp?: number;
  unique_name?: string;
  [clave: string]: unknown;
}

export function leerPayloadJwt(token: string): PayloadJwt | null {
  const partes = token.split('.');
  if (partes.length !== 3 || partes.some((p) => p.length === 0)) return null;
  try {
    const base64 = partes[1].replace(/-/g, '+').replace(/_/g, '/');
    const relleno = base64.padEnd(base64.length + ((4 - (base64.length % 4)) % 4), '=');
    const json = decodeURIComponent(
      atob(relleno)
        .split('')
        .map((c) => '%' + c.charCodeAt(0).toString(16).padStart(2, '0'))
        .join(''),
    );
    const payload = JSON.parse(json) as unknown;
    return typeof payload === 'object' && payload !== null ? (payload as PayloadJwt) : null;
  } catch {
    return null;
  }
}

export function jwtExpirado(payload: PayloadJwt, ahoraMs = Date.now()): boolean {
  return typeof payload.exp === 'number' && payload.exp * 1000 <= ahoraMs;
}
