import { Injectable, inject } from '@angular/core';
import { MatDialog } from '@angular/material/dialog';
import { Observable, map } from 'rxjs';
import {
  DatosConfirmacion,
  DialogoConfirmacionComponent,
} from '../../shared/components/dialogo-confirmacion/dialogo-confirmacion.component';

/** Dialogos de confirmacion para operaciones con efecto (reserva, pago, entrega, cancelacion). */
@Injectable({ providedIn: 'root' })
export class ConfirmacionService {
  private readonly dialog = inject(MatDialog);

  confirmar(datos: DatosConfirmacion): Observable<boolean> {
    return this.dialog
      .open(DialogoConfirmacionComponent, { data: datos, width: '480px', maxWidth: '95vw', autoFocus: 'dialog' })
      .afterClosed()
      .pipe(map((r) => r === true));
  }
}
