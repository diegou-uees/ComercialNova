import { Component } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'cn-no-encontrado',
  imports: [MatIconModule, MatButtonModule, RouterLink],
  template: `
    <section class="cn-tarjeta pantalla-error">
      <mat-icon aria-hidden="true">travel_explore</mat-icon>
      <h1>Página no encontrada</h1>
      <p>La dirección no corresponde a ninguna pantalla del sistema.</p>
      <a mat-flat-button routerLink="/dashboard">Ir al inicio</a>
    </section>
  `,
  styleUrl: './pantalla-error.scss',
})
export class NoEncontradoComponent {}
