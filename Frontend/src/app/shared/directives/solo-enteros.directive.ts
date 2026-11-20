import { Directive, HostListener } from '@angular/core';

/** Impide escribir signos, decimales o exponentes en campos de cantidad. La validacion real sigue en el formulario. */
@Directive({ selector: 'input[cnSoloEnteros]' })
export class SoloEnterosDirective {
  @HostListener('keydown', ['$event'])
  protected alPresionar(evento: KeyboardEvent): void {
    if (['e', 'E', '+', '-', '.', ','].includes(evento.key)) evento.preventDefault();
  }
}
