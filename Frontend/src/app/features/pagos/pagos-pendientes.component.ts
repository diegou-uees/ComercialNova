import { Component, OnInit, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatTableModule } from '@angular/material/table';
import { RouterLink } from '@angular/router';
import { PedidoResumenDto } from '../../core/models/api.models';
import { ErrorApi } from '../../core/services/error-api';
import { EncabezadoPaginaComponent } from '../../shared/components/encabezado-pagina/encabezado-pagina.component';
import { EstadoVacioComponent } from '../../shared/components/estado-vacio/estado-vacio.component';
import { PanelErrorComponent } from '../../shared/components/panel-error/panel-error.component';
import { DineroPipe } from '../../shared/pipes/dinero.pipe';
import { FechaPipe } from '../../shared/pipes/fecha.pipe';
import { PedidosService } from '../pedidos/pedidos.service';

/** Pedidos RESERVADO: los unicos que el backend acepta pagar. */
@Component({
  selector: 'cn-pagos-pendientes',
  imports: [RouterLink, MatTableModule, MatPaginatorModule, MatButtonModule, MatIconModule, EncabezadoPaginaComponent,
    PanelErrorComponent, EstadoVacioComponent, DineroPipe, FechaPipe],
  template: `
    <div class="cn-pagina">
      <cn-encabezado-pagina titulo="Pagos pendientes" subtitulo="Pedidos con inventario reservado. Pago simulado: no se procesan tarjetas ni transferencias reales.">
        <button mat-stroked-button type="button" (click)="cargar()"><mat-icon>refresh</mat-icon> Actualizar</button>
      </cn-encabezado-pagina>
      @if (error(); as e) {
        <cn-panel-error [error]="e" (reintentar)="cargar()" />
      } @else {
        <div class="cn-tabla-contenedor">
          <table mat-table [dataSource]="pedidos()" aria-label="Pedidos reservados pendientes de pago">
            <ng-container matColumnDef="pedidoId"><th mat-header-cell *matHeaderCellDef>Pedido</th>
              <td mat-cell *matCellDef="let p"><a [routerLink]="['/pedidos', p.pedidoId]">#{{ p.pedidoId }}</a></td></ng-container>
            <ng-container matColumnDef="cliente"><th mat-header-cell *matHeaderCellDef>Cliente</th><td mat-cell *matCellDef="let p">{{ p.cliente }}</td></ng-container>
            <ng-container matColumnDef="fecha"><th mat-header-cell *matHeaderCellDef>Fecha</th><td mat-cell *matCellDef="let p">{{ p.fecha | fecha }}</td></ng-container>
            <ng-container matColumnDef="usuario"><th mat-header-cell *matHeaderCellDef>Vendedor</th><td mat-cell *matCellDef="let p">{{ p.usuario }}</td></ng-container>
            <ng-container matColumnDef="total"><th mat-header-cell *matHeaderCellDef class="cn-numero">Total</th><td mat-cell *matCellDef="let p" class="cn-numero">{{ p.total | dinero }}</td></ng-container>
            <ng-container matColumnDef="acciones"><th mat-header-cell *matHeaderCellDef><span class="sr-only">Acciones</span></th>
              <td mat-cell *matCellDef="let p"><a mat-flat-button class="cn-boton-exito" [routerLink]="[p.pedidoId]"><mat-icon>payments</mat-icon> Revisar y pagar</a></td></ng-container>
            <tr mat-header-row *matHeaderRowDef="columnas"></tr>
            <tr mat-row *matRowDef="let fila; columns: columnas"></tr>
          </table>
          @if (!cargando() && pedidos().length === 0) { <cn-estado-vacio mensaje="No hay pedidos reservados pendientes de pago." icono="payments" /> }
          <mat-paginator [length]="total()" [pageIndex]="pagina" [pageSize]="20" [hidePageSize]="true" (page)="cambiarPagina($event)" aria-label="Paginación" />
        </div>
        <p class="cn-nota">La vigencia de cada reserva se verifica al abrir el pedido.</p>
      }
    </div>
  `,
})
export class PagosPendientesComponent implements OnInit {
  private readonly servicio = inject(PedidosService);
  protected readonly columnas = ['pedidoId', 'cliente', 'fecha', 'usuario', 'total', 'acciones'];
  protected readonly pedidos = signal<PedidoResumenDto[]>([]);
  protected readonly total = signal(0);
  protected readonly cargando = signal(false);
  protected readonly error = signal<ErrorApi | null>(null);
  protected pagina = 0;

  ngOnInit(): void {
    this.cargar();
  }

  protected cambiarPagina(e: PageEvent): void {
    this.pagina = e.pageIndex;
    this.cargar();
  }

  cargar(): void {
    this.cargando.set(true);
    this.error.set(null);
    this.servicio.listar({ estado: 'RESERVADO', pagina: this.pagina + 1, tamanoPagina: 20 }).subscribe({
      next: (r) => {
        this.pedidos.set(r.items);
        this.total.set(r.totalRegistros);
        this.cargando.set(false);
      },
      error: (e: ErrorApi) => {
        this.error.set(e);
        this.cargando.set(false);
      },
    });
  }
}
