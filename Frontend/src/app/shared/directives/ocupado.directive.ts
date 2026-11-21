import { Directive, input } from '@angular/core';

/**
 * Anuncia a tecnologias de asistencia que un boton tiene una operacion en curso (aria-busy).
 * El bloqueo del doble clic se hace con [disabled] y la senal `procesando` del componente.
 */
@Directive({
  selector: 'button[cnOcupado]',
  host: { '[attr.aria-busy]': 'cnOcupado() ? "true" : null' },
})
export class OcupadoDirective {
  readonly cnOcupado = input(false);
}
