import { Component, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';

export interface DatosConfirmacion {
  titulo: string;
  mensaje: string;
  /** Lineas adicionales (por ejemplo, el total a pagar). */
  detalles?: string[];
  textoConfirmar?: string;
  textoCancelar?: string;
  tono?: 'normal' | 'peligro' | 'exito';
}

@Component({
  selector: 'cn-dialogo-confirmacion',
  imports: [MatDialogModule, MatButtonModule, MatIconModule],
  template: `
    <h2 mat-dialog-title>{{ datos.titulo }}</h2>
    <mat-dialog-content>
      <p>{{ datos.mensaje }}</p>
      @if (datos.detalles?.length) {
        <ul class="detalles">
          @for (d of datos.detalles; track $index) { <li>{{ d }}</li> }
        </ul>
      }
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <button mat-button type="button" [mat-dialog-close]="false">{{ datos.textoCancelar ?? 'Volver' }}</button>
      <button mat-flat-button type="button" [mat-dialog-close]="true" cdkFocusInitial
              [class.cn-boton-peligro]="datos.tono === 'peligro'" [class.cn-boton-exito]="datos.tono === 'exito'">
        {{ datos.textoConfirmar ?? 'Confirmar' }}
      </button>
    </mat-dialog-actions>
  `,
  styles: `.detalles { margin: 8px 0 0; padding-left: 20px; } .detalles li { margin: 2px 0; }`,
})
export class DialogoConfirmacionComponent {
  protected readonly datos = inject<DatosConfirmacion>(MAT_DIALOG_DATA);
}
