import { formatCurrency } from '@angular/common';
import { LOCALE_ID, Pipe, PipeTransform, inject } from '@angular/core';

/** Montos en dolares (USD), moneda oficial de Ecuador. */
@Pipe({ name: 'dinero' })
export class DineroPipe implements PipeTransform {
  private readonly locale = inject(LOCALE_ID);

  transform(valor: number | null | undefined): string {
    if (valor === null || valor === undefined || Number.isNaN(valor)) return '—';
    return formatCurrency(valor, this.locale, '$', 'USD', '1.2-2');
  }
}
