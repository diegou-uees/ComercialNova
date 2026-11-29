import { Component, OnInit, inject, input, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { RouterLink } from '@angular/router';
import { FacturaDto } from '../../core/models/api.models';
import { ErrorApi } from '../../core/services/error-api';
import { EncabezadoPaginaComponent } from '../../shared/components/encabezado-pagina/encabezado-pagina.component';
import { PanelErrorComponent } from '../../shared/components/panel-error/panel-error.component';
import { DineroPipe } from '../../shared/pipes/dinero.pipe';
import { FechaPipe } from '../../shared/pipes/fecha.pipe';
import { FacturasService } from './facturas.service';

/** Pantalla 15. Factura interna con vista imprimible (CSS @media print). */
@Component({
  selector: 'cn-factura-detalle',
  imports: [RouterLink, MatButtonModule, MatIconModule, EncabezadoPaginaComponent, PanelErrorComponent, DineroPipe, FechaPipe],
  templateUrl: './factura-detalle.component.html',
  styleUrl: './factura-detalle.component.scss',
})
export class FacturaDetalleComponent implements OnInit {
  private readonly facturas = inject(FacturasService);

  /** Ruta /facturas/:id o /facturas/pedido/:pedidoId */
  readonly id = input<string>();
  readonly pedidoId = input<string>();

  protected readonly factura = signal<FacturaDto | null>(null);
  protected readonly error = signal<ErrorApi | null>(null);

  ngOnInit(): void {
    this.cargar();
  }

  cargar(): void {
    this.error.set(null);
    const pedidoId = Number(this.pedidoId());
    const consulta = this.pedidoId() ? this.facturas.porPedido(pedidoId) : this.facturas.obtener(Number(this.id()));
    consulta.subscribe({ next: (f) => this.factura.set(f), error: (e: ErrorApi) => this.error.set(e) });
  }

  imprimir(): void {
    window.print();
  }
}
