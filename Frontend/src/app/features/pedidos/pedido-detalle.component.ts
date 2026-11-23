import { Component, DestroyRef, OnInit, computed, inject, input, numberAttribute, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatTooltipModule } from '@angular/material/tooltip';
import { Router, RouterLink } from '@angular/router';
import { catchError, filter, forkJoin, interval, map, of, switchMap, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ClienteDto, PedidoDto, StockDto } from '../../core/models/api.models';
import { ConfirmacionService } from '../../core/services/confirmacion.service';
import { ErrorApi } from '../../core/services/error-api';
import { NotificacionService } from '../../core/services/notificacion.service';
import { CantidadesStockComponent } from '../../shared/components/cantidades-stock/cantidades-stock.component';
import { EncabezadoPaginaComponent } from '../../shared/components/encabezado-pagina/encabezado-pagina.component';
import { EstadoChipComponent } from '../../shared/components/estado-chip/estado-chip.component';
import { LineaTiempoPedidoComponent } from '../../shared/components/linea-tiempo-pedido/linea-tiempo-pedido.component';
import { PanelErrorComponent } from '../../shared/components/panel-error/panel-error.component';
import { ProblemaStockComponent } from '../../shared/components/problema-stock/problema-stock.component';
import { OcupadoDirective } from '../../shared/directives/ocupado.directive';
import { DineroPipe } from '../../shared/pipes/dinero.pipe';
import { FechaPipe } from '../../shared/pipes/fecha.pipe';
import { ClientesService } from '../clientes/clientes.service';
import { InventarioService } from '../inventario/inventario.service';
import { PedidosService } from './pedidos.service';
import { evaluarReservaParaPago, minutosRestantes, puedeCancelar, puedeEntregar, puedeReservar, vencimientoReserva } from './reglas-pedido';

type Operacion = 'reservar' | 'entregar' | 'cancelar';

/**
 * Pantallas 12 y 13. Detalle del pedido con linea de tiempo y acciones. Cada accion:
 * confirma, bloquea el boton mientras espera, invoca la API una sola vez y recarga pedido y existencias.
 * La disponibilidad mostrada nunca se usa para decidir: el servidor es la autoridad.
 */
@Component({
  selector: 'cn-pedido-detalle',
  imports: [
    RouterLink, MatButtonModule, MatIconModule, MatTooltipModule, MatProgressSpinnerModule, EncabezadoPaginaComponent,
    PanelErrorComponent, EstadoChipComponent, LineaTiempoPedidoComponent, ProblemaStockComponent, CantidadesStockComponent,
    OcupadoDirective, DineroPipe, FechaPipe,
  ],
  templateUrl: './pedido-detalle.component.html',
  styleUrl: './pedido-detalle.component.scss',
})
export class PedidoDetalleComponent implements OnInit {
  private readonly pedidos = inject(PedidosService);
  private readonly clientes = inject(ClientesService);
  private readonly inventario = inject(InventarioService);
  private readonly confirmacion = inject(ConfirmacionService);
  private readonly notificacion = inject(NotificacionService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  readonly id = input.required({ transform: numberAttribute });

  protected readonly pedido = signal<PedidoDto | null>(null);
  protected readonly cliente = signal<ClienteDto | null>(null);
  protected readonly stock = signal<StockDto[]>([]);
  protected readonly stockConsultado = signal<Date | null>(null);
  protected readonly errorCarga = signal<ErrorApi | null>(null);
  /** Operacion en curso: bloquea todas las acciones (evita doble clic y operaciones cruzadas). */
  protected readonly procesando = signal<Operacion | null>(null);
  protected readonly errorStock = signal<ErrorApi | null>(null);
  protected readonly errorOperacion = signal<ErrorApi | null>(null);
  protected readonly ahora = signal(new Date());
  protected readonly renovarPermitido = environment.permitirRenovarReservaVencida;

  protected readonly vencimiento = computed(() => {
    const p = this.pedido();
    return p ? vencimientoReserva(p) : null;
  });
  protected readonly minutos = computed(() => minutosRestantes(this.vencimiento(), this.ahora()));
  protected readonly estadoReservaPago = computed(() => {
    const p = this.pedido();
    return p ? evaluarReservaParaPago(p, this.ahora()) : 'no-aplica';
  });
  protected readonly alertaVencimiento = environment.minutosAlertaVencimiento;

  protected readonly acciones = computed(() => {
    const p = this.pedido();
    return {
      reservar: !!p && puedeReservar(p) && !this.errorStock(),
      pagar: !!p && this.estadoReservaPago() === 'vigente',
      entregar: !!p && puedeEntregar(p),
      cancelar: !!p && puedeCancelar(p),
    };
  });

  ngOnInit(): void {
    this.cargar();
    // Reloj para el tiempo restante de la reserva (la decision final sigue siendo del servidor).
    interval(30_000).pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.ahora.set(new Date()));
  }

  cargar(): void {
    this.errorCarga.set(null);
    this.pedidos.obtener(this.id()).pipe(
      tap((p) => this.pedido.set(p)),
      switchMap((p) => forkJoin({
        cliente: this.clientes.obtener(p.clienteId).pipe(catchError(() => of(null))),
        stock: this.consultarStock(p),
      })),
    ).subscribe({
      next: ({ cliente, stock }) => {
        this.cliente.set(cliente);
        this.aplicarStock(stock);
      },
      error: (e: ErrorApi) => this.errorCarga.set(e),
    });
  }

  confirmarReserva(): void {
    const p = this.pedido();
    if (!p || this.procesando()) return;
    this.confirmacion.confirmar({
      titulo: `Confirmar reserva del pedido #${p.pedidoId}`,
      mensaje: 'El servidor verificará la disponibilidad en este momento y reservará todas las líneas o ninguna.',
      detalles: [`Bodega: ${p.bodega}`, `${p.detalles.length} producto(s)`, 'La reserva vence según el parámetro RESERVA_MINUTOS del servidor.'],
      textoConfirmar: 'Confirmar reserva',
    }).pipe(filter(Boolean)).subscribe(() => {
      if (this.procesando()) return;
      this.procesando.set('reservar');
      this.errorStock.set(null);
      this.errorOperacion.set(null);
      this.pedidos.reservar(p.pedidoId).subscribe({
        next: (actualizado) => {
          this.procesando.set(null);
          this.pedido.set(actualizado);
          const vence = vencimientoReserva(actualizado);
          this.notificacion.exito(`Reserva confirmada. Estado ${actualizado.estado}${vence ? `; vence ${vence.toLocaleTimeString('es-EC', { hour: '2-digit', minute: '2-digit' })}` : ''}.`);
          this.refrescarStock();
        },
        error: (e: ErrorApi) => this.alFallar(e, 'reservar'),
      });
    });
  }

  confirmarEntrega(): void {
    const p = this.pedido();
    if (!p || this.procesando()) return;
    this.confirmacion.confirmar({
      titulo: `Confirmar entrega del pedido #${p.pedidoId}`,
      mensaje: 'Se descontará el stock físico, se consumirán las reservas y se registrará la salida en el Kardex.',
      detalles: p.detalles.map((d) => `${d.cantidad} × ${d.sku} ${d.descripcionSnapshot}`),
      textoConfirmar: 'Confirmar entrega',
      tono: 'exito',
    }).pipe(filter(Boolean)).subscribe(() => this.ejecutar('entregar', () => this.pedidos.entregar(p.pedidoId),
      'Entrega registrada. Stock físico descontado y Kardex actualizado.'));
  }

  confirmarCancelacion(): void {
    const p = this.pedido();
    if (!p || this.procesando()) return;
    this.confirmacion.confirmar({
      titulo: `Cancelar pedido #${p.pedidoId}`,
      mensaje: p.estado === 'RESERVADO'
        ? 'Se liberarán las reservas. El stock físico no cambia. Esta acción no se puede deshacer.'
        : 'El pedido quedará CANCELADO. Esta acción no se puede deshacer.',
      textoConfirmar: 'Cancelar pedido',
      textoCancelar: 'Volver',
      tono: 'peligro',
    }).pipe(filter(Boolean)).subscribe(() => this.ejecutar('cancelar', () => this.pedidos.cancelar(p.pedidoId), 'Pedido cancelado.'));
  }

  crearPedidoDesdeEste(): void {
    const p = this.pedido();
    if (p) void this.router.navigate(['/pedidos/nuevo'], { queryParams: { desde: p.pedidoId } });
  }

  protected stockDe(productoId: number): StockDto | undefined {
    return this.stock().find((s) => s.productoId === productoId);
  }

  private ejecutar(op: Operacion, llamada: () => ReturnType<PedidosService['entregar']>, mensaje: string): void {
    if (this.procesando()) return;
    this.procesando.set(op);
    this.errorOperacion.set(null);
    llamada().subscribe({
      next: (actualizado) => {
        this.procesando.set(null);
        this.pedido.set(actualizado);
        this.notificacion.exito(mensaje);
        this.refrescarStock();
      },
      error: (e: ErrorApi) => this.alFallar(e, op),
    });
  }

  /** Error de operacion: se muestra y se recargan pedido y stock reales. No se reintenta. */
  private alFallar(e: ErrorApi, op: Operacion): void {
    this.procesando.set(null);
    if (op === 'reservar' && e.codigo === 'STOCK_INSUFICIENTE') {
      this.errorStock.set(e);
    } else {
      this.errorOperacion.set(e);
      if (e.status !== 403 && e.status !== 0 && e.status < 500) this.notificacion.error(e.mensaje);
    }
    if (e.status === 409 || e.status === 404) this.cargar();
    else this.refrescarStock();
  }

  private refrescarStock(): void {
    const p = this.pedido();
    if (p) this.consultarStock(p).subscribe((s) => this.aplicarStock(s));
  }

  private aplicarStock(stock: StockDto[]): void {
    this.stock.set(stock);
    this.stockConsultado.set(new Date());
  }

  /** Existencias actuales de los productos del pedido en su bodega. */
  private consultarStock(p: PedidoDto) {
    if (!p.detalles.length) return of([] as StockDto[]);
    return forkJoin(p.detalles.map((d) => this.inventario.stock({ productoId: d.productoId, bodegaId: p.bodegaId, tamanoPagina: 1 }).pipe(
      map((r) => r.items[0] ?? null),
      catchError(() => of(null)),
    ))).pipe(map((filas) => filas.filter((f): f is StockDto => f !== null)));
  }
}
