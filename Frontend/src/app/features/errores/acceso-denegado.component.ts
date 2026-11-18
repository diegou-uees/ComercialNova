import { Component } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'cn-acceso-denegado',
  imports: [MatIconModule, MatButtonModule, RouterLink],
  template: `
    <section class="cn-tarjeta pantalla-error">
      <mat-icon aria-hidden="true" class="bloqueo">lock</mat-icon>
      <h1>Acceso denegado</h1>
      <p>El servidor rechazó la operación para su usuario (HTTP 403).
        Los permisos se asignan por rol en la base de datos (VENDEDOR, BODEGUERO, ADMINISTRADOR).</p>
      <a mat-flat-button routerLink="/dashboard">Ir al inicio</a>
    </section>
  `,
  styleUrl: './pantalla-error.scss',
})
export class AccesoDenegadoComponent {}
