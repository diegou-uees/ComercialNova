import { formatDate } from '@angular/common';
import { LOCALE_ID, Pipe, PipeTransform, inject } from '@angular/core';
import { environment } from '../../../environments/environment';

const ZONAS: Record<string, string> = { 'America/Guayaquil': '-0500', 'Pacific/Galapagos': '-0600', 'UTC': '+0000' };

/** Fecha UTC del servidor mostrada en la zona horaria configurada (Ecuador por defecto). */
@Pipe({ name: 'fecha' })
export class FechaPipe implements PipeTransform {
  private readonly locale = inject(LOCALE_ID);

  transform(valor: string | Date | null | undefined, formato: 'fechaHora' | 'fecha' | 'hora' = 'fechaHora'): string {
    if (!valor) return '—';
    const patron = { fechaHora: 'dd/MM/yyyy HH:mm', fecha: 'dd/MM/yyyy', hora: 'HH:mm' }[formato];
    return formatDate(valor, patron, this.locale, ZONAS[environment.zonaHoraria] ?? undefined);
  }
}
