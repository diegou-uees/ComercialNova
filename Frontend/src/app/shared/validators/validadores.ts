import { AbstractControl, FormArray, ValidationErrors, ValidatorFn } from '@angular/forms';

/** Entero mayor que cero y no mayor que `maximo` (el backend limita 10 000 por linea). */
export function enteroPositivo(maximo = 10_000): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const valor = control.value;
    if (valor === null || valor === undefined || valor === '') return null;
    const numero = Number(valor);
    if (!Number.isInteger(numero)) return { entero: true };
    if (numero <= 0) return { positivo: true };
    if (numero > maximo) return { maximo: { maximo } };
    return null;
  };
}

/** El detalle no puede repetir producto: nova.detalle_pedido tiene UNIQUE(pedido_id, producto_id). */
export function sinProductosRepetidos(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    if (!(control instanceof FormArray)) return null;
    const ids = control.controls.map((c) => c.get('productoId')?.value as number | null).filter((v): v is number => v != null);
    return new Set(ids).size !== ids.length ? { productoRepetido: true } : null;
  };
}

export function minimoLineas(minimo = 1): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null =>
    control instanceof FormArray && control.length < minimo ? { sinLineas: true } : null;
}

/** Desde <= hasta (fechas ISO o Date). */
export function rangoFechas(campoDesde = 'desde', campoHasta = 'hasta'): ValidatorFn {
  return (grupo: AbstractControl): ValidationErrors | null => {
    const desde = grupo.get(campoDesde)?.value;
    const hasta = grupo.get(campoHasta)?.value;
    return desde && hasta && new Date(desde) > new Date(hasta) ? { rangoFechas: true } : null;
  };
}

/** Mensaje legible para errores de validacion comunes. */
export function mensajeValidacion(errores: ValidationErrors | null | undefined): string {
  if (!errores) return '';
  if (errores['required']) return 'Este campo es obligatorio.';
  if (errores['entero']) return 'Ingrese un número entero.';
  if (errores['positivo']) return 'La cantidad debe ser mayor que cero.';
  if (errores['maximo']) return `No puede superar ${errores['maximo'].maximo}.`;
  if (errores['maxlength']) return `Máximo ${errores['maxlength'].requiredLength} caracteres.`;
  if (errores['servidor']) return String(errores['servidor']);
  return 'Valor no válido.';
}
