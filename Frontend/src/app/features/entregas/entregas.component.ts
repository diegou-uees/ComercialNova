import { Component, OnInit, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatExpansionModule } from '@angular/material/expansion';
import { MatIconModule } from '@angular/material/icon';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { RouterLink } from '@angular/router';
import { catchError, filter, forkJoin, map, of } from 'rxjs';
import { PedidoDto, PedidoResumenDto, StockDto } from '../../core/models/api.models';
import { ConfirmacionService } from '../../core/services/confirmacion.service';
import { ErrorApi } from '../../core/services/error-api';
import { NotificacionService } from '../../core/services/notificacion.service';
import { CantidadesStockComponent } from '../../shared/components/cantidades-stock/cantidades-stock.component';
import { EncabezadoPaginaComponent } from '../../shared/components/encabezado-pagina/encabezado-pagina.component';
import { EstadoChipComponent } from '../../shared/components/estado-chip/estado-chip.component';
import { EstadoVacioComponent } from '../../shared/components/estado-vacio/estado-vacio.component';
import { PanelErrorComponent } from '../../shared/components/panel-error/panel-error.component';
import { OcupadoDirective } from '../../shared/directives/ocupado.directive';
import { DineroPipe } from '../../shared/pipes/dinero.pipe';
import { FechaPipe } from '../../shared/pipes/fecha.pipe';
import { InventarioService } from '../inventario/inventario.service';
import { PedidosService } from '../pedidos/pedidos.service';

export interface ResultadoEntrega {
  pedido: PedidoDto;
  stock: StockDto[];
}

/**
 * Pantalla 16. Pedidos FACTURADO (pagados) pendientes de entrega. La entrega la ejecuta nova.entregar_pedido:
 * descuenta el fisico, consume la reserva y registra el Kardex. Angular no modifica existencias.
 */
@Component({
  selector: 'cn-entregas',
  imports: [
    RouterLink, MatExpansionModule, MatButtonModule, MatIconModule, MatPaginatorModule, MatProgressSpinnerModule,
    EncabezadoPaginaComponent, PanelErrorComponent, EstadoChipComponent, EstadoVacioComponent, CantidadesStockComponent,
    OcupadoDirective, DineroPipe, FechaPipe,
  ],
  templateUrl: './entregas.component.html',
  styleUrl: './entregas.component.scss',
})
export class EntregasComponent implements OnInit {
  private readonly pedidos = inject(PedidosService);
  private readonly inventario = inject(InventarioService);
  private readonly confirmacion = inject(ConfirmacionService);
  private readonly notificacion = inject(NotificacionService);

  protected readonly pendientes = signal<PedidoResumenDto[]>([]);
  protected readonly detalles = signal<Record<number, PedidoDto>>({});
  protected readonly total = signal(0);
  protected readonly cargando = signal(false);
  protected readonly error = signal<ErrorApi | null>(null);
  protected readonly procesando = signal<number | null>(null);
  protected readonly errorEntrega = signal<{ pedidoId: number; error: ErrorApi } | null>(null);
  protected readonly resultado = signal<ResultadoEntrega | null>(null);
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
    this.pedidos.listar({ estado: 'FACTURADO', pagina: this.pagina + 1, tamanoPagina: 20 }).subscribe({
      next: (r) => {
        this.pendientes.set(r.items);
        this.total.set(r.totalRegistros);
        this.cargando.set(false);
      },
      error: (e: ErrorApi) => {
        this.error.set(e);
        this.cargando.set(false);
      },
    });
  }

  /** Carga productos y factura al expandir el pedido. */
  verDetalle(pedidoId: number): void {
    if (this.detalles()[pedidoId]) return;
    this.pedidos.obtener(pedidoId).subscribe({
      next: (p) => this.detalles.update((d) => ({ ...d, [pedidoId]: p })),
      error: (e: ErrorApi) => this.errorEntrega.set({ pedidoId, error: e }),
    });
  }

  confirmarEntrega(resumen: PedidoResumenDto): void {
    if (this.procesando() !== null) return;
    const detalle = this.detalles()[resumen.pedidoId];
    this.confirmacion.confirmar({
      titulo: `Confirmar entrega del pedido #${resumen.pedidoId}`,
      mensaje: 'Se descontará el stock físico, se consumirán las reservas y se registrará la salida en el Kardex.',
      detalles: detalle ? detalle.detalles.map((d) => `${d.cantidad} × ${d.sku} ${d.descripcionSnapshot}`) : [`Cliente: ${resumen.cliente}`],
      textoConfirmar: 'Confirmar entrega',
      tono: 'exito',
    }).pipe(filter(Boolean)).subscribe(() => {
      if (this.procesando() !== null) return;
      this.procesando.set(resumen.pedidoId);
      this.errorEntrega.set(null);
      this.resultado.set(null);
      this.pedidos.entregar(resumen.pedidoId).subscribe({
        next: (pedido) => {
          this.procesando.set(null);
          this.notificacion.exito(`Pedido #${pedido.pedidoId} entregado.`);
          // Se vuelve a consultar el stock real de los productos entregados.
          this.consultarStock(pedido).subscribe((stock) => this.resultado.set({ pedido, stock }));
          this.cargar();
        },
        error: (e: ErrorApi) => {
          this.procesando.set(null);
          this.errorEntrega.set({ pedidoId: resumen.pedidoId, error: e });
          this.cargar();
        },
      });
    });
  }

  private consultarStock(p: PedidoDto) {
    return forkJoin(p.detalles.map((d) => this.inventario.stock({ productoId: d.productoId, bodegaId: p.bodegaId, tamanoPagina: 1 }).pipe(
      map((r) => r.items[0] ?? null),
      catchError(() => of(null)),
    ))).pipe(map((f) => f.filter((s): s is StockDto => s !== null)));
  }
}
