import { Injectable, inject } from '@angular/core';
import { MatSnackBar } from '@angular/material/snack-bar';

/** Notificaciones breves. Usa aria-live del snackbar de Material (anunciadas por lectores de pantalla). */
@Injectable({ providedIn: 'root' })
export class NotificacionService {
  private readonly snack = inject(MatSnackBar);

  exito(mensaje: string): void {
    this.snack.open(mensaje, 'Cerrar', { duration: 5000, panelClass: 'cn-snack-exito', politeness: 'polite' });
  }

  advertencia(mensaje: string): void {
    this.snack.open(mensaje, 'Cerrar', { duration: 7000, panelClass: 'cn-snack-advertencia', politeness: 'polite' });
  }

  error(mensaje: string): void {
    this.snack.open(mensaje, 'Cerrar', { duration: 9000, panelClass: 'cn-snack-error', politeness: 'assertive' });
  }
}
