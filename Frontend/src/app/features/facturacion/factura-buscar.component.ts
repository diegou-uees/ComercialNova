import { Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatTableModule } from '@angular/material/table';
import { Router, RouterLink } from '@angular/router';
import { forkJoin, map } from 'rxjs';
import { PedidoResumenDto } from '../../core/models/api.models';
import { EncabezadoPaginaComponent } from '../../shared/components/encabezado-pagina/encabezado-pagina.component';
import { EstadoChipComponent } from '../../shared/components/estado-chip/estado-chip.component';
import { DineroPipe } from '../../shared/pipes/dinero.pipe';
import { FechaPipe } from '../../shared/pipes/fecha.pipe';
import { PedidosService } from '../pedidos/pedidos.service';

/**
 * La API no tiene listado de facturas: se busca por numero de pedido o identificador de factura,
 * y se listan los pedidos facturados recientes (estados FACTURADO y ENTREGADO).
 */
@Component({
  selector: 'cn-factura-buscar',
  imports: [ReactiveFormsModule, RouterLink, MatFormFieldModule, MatInputModule, MatButtonModule, MatIconModule, MatTableModule,
    EncabezadoPaginaComponent, EstadoChipComponent, DineroPipe, FechaPipe],
  template: `
    <div class="cn-pagina">
      <cn-encabezado-pagina titulo="Facturación" subtitulo="Facturas. No son comprobantes electrónicos autorizados por el SRI." />
      <section class="cn-tarjeta" aria-labelledby="t-buscar">
        <h2 id="t-buscar">Consultar factura</h2>
        <form [formGroup]="formulario" (ngSubmit)="buscar()" class="cn-filtros" novalidate>
          <mat-form-field>
            <mat-label>Buscar por</mat-label>
            <select matNativeControl formControlName="tipo">
              <option value="pedido">Número de pedido</option>
              <option value="factura">Identificador de factura</option>
            </select>
          </mat-form-field>
          <mat-form-field>
            <mat-label>Número</mat-label>
            <input matInput type="number" min="1" formControlName="numero" required>
            @if (formulario.controls.numero.invalid && formulario.controls.numero.touched) { <mat-error>Ingrese un número válido.</mat-error> }
          </mat-form-field>
          <button mat-flat-button type="submit"><mat-icon>search</mat-icon> Consultar</button>
        </form>
      </section>
      <section class="cn-tarjeta" aria-labelledby="t-recientes">
        <h2 id="t-recientes">Pedidos facturados recientes</h2>
        <div class="cn-tabla-contenedor">
          <table mat-table [dataSource]="recientes()" aria-label="Pedidos facturados recientes">
            <ng-container matColumnDef="pedidoId"><th mat-header-cell *matHeaderCellDef>Pedido</th><td mat-cell *matCellDef="let p">#{{ p.pedidoId }}</td></ng-container>
            <ng-container matColumnDef="cliente"><th mat-header-cell *matHeaderCellDef>Cliente</th><td mat-cell *matCellDef="let p">{{ p.cliente }}</td></ng-container>
            <ng-container matColumnDef="fecha"><th mat-header-cell *matHeaderCellDef>Fecha del pedido</th><td mat-cell *matCellDef="let p">{{ p.fecha | fecha }}</td></ng-container>
            <ng-container matColumnDef="total"><th mat-header-cell *matHeaderCellDef class="cn-numero">Total</th><td mat-cell *matCellDef="let p" class="cn-numero">{{ p.total | dinero }}</td></ng-container>
            <ng-container matColumnDef="estado"><th mat-header-cell *matHeaderCellDef>Estado</th><td mat-cell *matCellDef="let p"><cn-estado-chip [estado]="p.estado" /></td></ng-container>
            <ng-container matColumnDef="factura"><th mat-header-cell *matHeaderCellDef><span class="sr-only">Factura</span></th>
              <td mat-cell *matCellDef="let p"><a mat-stroked-button [routerLink]="['pedido', p.pedidoId]">Ver factura</a></td></ng-container>
            <tr mat-header-row *matHeaderRowDef="columnas"></tr>
            <tr mat-row *matRowDef="let fila; columns: columnas"></tr>
          </table>
        </div>
      </section>
    </div>
  `,
})
export class FacturaBuscarComponent implements OnInit {
  private readonly router = inject(Router);
  private readonly pedidos = inject(PedidosService);
  protected readonly columnas = ['pedidoId', 'cliente', 'fecha', 'total', 'estado', 'factura'];
  protected readonly recientes = signal<PedidoResumenDto[]>([]);

  protected readonly formulario = inject(FormBuilder).nonNullable.group({
    tipo: ['pedido' as 'pedido' | 'factura'],
    numero: [null as number | null, [Validators.required, Validators.min(1)]],
  });

  ngOnInit(): void {
    forkJoin([
      this.pedidos.listar({ estado: 'FACTURADO', tamanoPagina: 10 }),
      this.pedidos.listar({ estado: 'ENTREGADO', tamanoPagina: 10 }),
    ])
      .pipe(map(([f, e]) => [...f.items, ...e.items].sort((a, b) => b.fecha.localeCompare(a.fecha)).slice(0, 15)))
      .subscribe({ next: (lista) => this.recientes.set(lista) });
  }

  buscar(): void {
    if (this.formulario.invalid) {
      this.formulario.markAllAsTouched();
      return;
    }
    const { tipo, numero } = this.formulario.getRawValue();
    void this.router.navigate(tipo === 'pedido' ? ['/facturas/pedido', numero] : ['/facturas', numero]);
  }
}
