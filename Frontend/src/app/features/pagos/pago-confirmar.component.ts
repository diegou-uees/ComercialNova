import { Component, OnInit, computed, inject, input, numberAttribute, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatRadioModule } from '@angular/material/radio';
import { RouterLink } from '@angular/router';
import { catchError, filter, forkJoin, of } from 'rxjs';
import { ClienteDto, FacturaDto, METODOS_PAGO, MetodoPago, PedidoDto } from '../../core/models/api.models';
import { ConfirmacionService } from '../../core/services/confirmacion.service';
import { ErrorApi } from '../../core/services/error-api';
import { NotificacionService } from '../../core/services/notificacion.service';
import { EncabezadoPaginaComponent } from '../../shared/components/encabezado-pagina/encabezado-pagina.component';
import { EstadoChipComponent } from '../../shared/components/estado-chip/estado-chip.component';
import { PanelErrorComponent } from '../../shared/components/panel-error/panel-error.component';
import { OcupadoDirective } from '../../shared/directives/ocupado.directive';
import { DineroPipe } from '../../shared/pipes/dinero.pipe';
import { FechaPipe } from '../../shared/pipes/fecha.pipe';
import { ClientesService } from '../clientes/clientes.service';
import { PedidosService } from '../pedidos/pedidos.service';
import { evaluarReservaParaPago, vencimientoReserva } from '../pedidos/reglas-pedido';

const ETIQUETAS_METODO: Record<MetodoPago, string> = { EFECTIVO: 'Efectivo', TARJETA: 'Tarjeta (simulada)', TRANSFERENCIA: 'Transferencia (simulada)' };

/**
 * Pantalla 14. El boton solo se habilita si el pedido, consultado al servidor en ese momento, esta RESERVADO
 * con reservas activas, completas y vigentes. El servidor vuelve a validarlo al pagar (409 RESERVA_NO_VIGENTE).
 */
@Component({
  selector: 'cn-pago-confirmar',
  imports: [
    ReactiveFormsModule, RouterLink, MatRadioModule, MatFormFieldModule, MatInputModule, MatButtonModule, MatIconModule,
    MatProgressSpinnerModule, EncabezadoPaginaComponent, PanelErrorComponent, EstadoChipComponent, OcupadoDirective, DineroPipe, FechaPipe,
  ],
  templateUrl: './pago-confirmar.component.html',
  styleUrl: './pago-confirmar.component.scss',
})
export class PagoConfirmarComponent implements OnInit {
  private readonly pedidos = inject(PedidosService);
  private readonly clientes = inject(ClientesService);
  private readonly confirmacion = inject(ConfirmacionService);
  private readonly notificacion = inject(NotificacionService);

  readonly id = input.required({ transform: numberAttribute });

  protected readonly metodos = METODOS_PAGO;
  protected readonly etiquetas = ETIQUETAS_METODO;
  protected readonly pedido = signal<PedidoDto | null>(null);
  protected readonly cliente = signal<ClienteDto | null>(null);
  protected readonly verificadoEn = signal<Date | null>(null);
  protected readonly errorCarga = signal<ErrorApi | null>(null);
  protected readonly errorPago = signal<ErrorApi | null>(null);
  protected readonly procesando = signal(false);
  protected readonly factura = signal<FacturaDto | null>(null);

  protected readonly formulario = inject(FormBuilder).nonNullable.group({
    metodo: ['' as MetodoPago | '', Validators.required],
    referencia: ['', Validators.maxLength(120)],
  });

  protected readonly estadoReserva = computed(() => {
    const p = this.pedido();
    const verificado = this.verificadoEn();
    return p && verificado ? evaluarReservaParaPago(p, verificado) : 'no-aplica';
  });
  protected readonly vencimiento = computed(() => {
    const p = this.pedido();
    return p ? vencimientoReserva(p) : null;
  });
  protected readonly puedePagar = computed(() => this.estadoReserva() === 'vigente' && !this.factura());

  ngOnInit(): void {
    this.verificar();
  }

  /** Consulta el pedido al servidor; se usa al entrar y antes de pagar. */
  verificar(): void {
    this.errorCarga.set(null);
    forkJoin({
      pedido: this.pedidos.obtener(this.id()),
    }).subscribe({
      next: ({ pedido }) => {
        this.pedido.set(pedido);
        this.verificadoEn.set(new Date());
        if (!this.cliente()) this.clientes.obtener(pedido.clienteId).pipe(catchError(() => of(null))).subscribe((c) => this.cliente.set(c));
      },
      error: (e: ErrorApi) => this.errorCarga.set(e),
    });
  }

  pagar(): void {
    const p = this.pedido();
    if (!p || this.procesando() || !this.puedePagar()) return;
    if (this.formulario.invalid) {
      this.formulario.markAllAsTouched();
      return;
    }
    const { metodo, referencia } = this.formulario.getRawValue();
    this.confirmacion.confirmar({
      titulo: `Confirmar pago del pedido #${p.pedidoId}`,
      mensaje: 'Se registrará un pago simulado por el total del pedido y se emitirá la factura interna.',
      detalles: [`Cliente: ${p.cliente}`, `Total: $${p.total.toFixed(2)}`, `Método: ${ETIQUETAS_METODO[metodo as MetodoPago]}`],
      textoConfirmar: 'Confirmar pago',
      tono: 'exito',
    }).pipe(filter(Boolean)).subscribe(() => {
      if (this.procesando()) return;
      this.procesando.set(true);
      this.errorPago.set(null);
      this.pedidos.pagar(p.pedidoId, { metodo: metodo as MetodoPago, referencia: referencia.trim() || null }).subscribe({
        next: (factura) => {
          this.procesando.set(false);
          this.factura.set(factura);
          this.notificacion.exito(`Pago confirmado. Factura interna ${factura.numero} emitida.`);
          this.verificar();
        },
        error: (e: ErrorApi) => {
          this.procesando.set(false);
          this.errorPago.set(e);
          this.verificar(); // el estado real puede haber cambiado (vencimiento, otro usuario)
        },
      });
    });
  }
}
