import { Component, OnInit, inject, input, numberAttribute, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatTableModule } from '@angular/material/table';
import { RouterLink } from '@angular/router';
import { ClienteDto, PedidoResumenDto } from '../../core/models/api.models';
import { ErrorApi } from '../../core/services/error-api';
import { EncabezadoPaginaComponent } from '../../shared/components/encabezado-pagina/encabezado-pagina.component';
import { EstadoChipComponent } from '../../shared/components/estado-chip/estado-chip.component';
import { EstadoVacioComponent } from '../../shared/components/estado-vacio/estado-vacio.component';
import { PanelErrorComponent } from '../../shared/components/panel-error/panel-error.component';
import { DineroPipe } from '../../shared/pipes/dinero.pipe';
import { FechaPipe } from '../../shared/pipes/fecha.pipe';
import { PedidosService } from '../pedidos/pedidos.service';
import { ClientesService } from './clientes.service';

@Component({
  selector: 'cn-cliente-ficha',
  imports: [
    RouterLink, MatTableModule, MatPaginatorModule, MatButtonModule, MatIconModule, EncabezadoPaginaComponent,
    PanelErrorComponent, EstadoChipComponent, EstadoVacioComponent, DineroPipe, FechaPipe,
  ],
  templateUrl: './cliente-ficha.component.html',
})
export class ClienteFichaComponent implements OnInit {
  private readonly clientes = inject(ClientesService);
  private readonly pedidos = inject(PedidosService);

  readonly id = input.required({ transform: numberAttribute });

  protected readonly cliente = signal<ClienteDto | null>(null);
  protected readonly error = signal<ErrorApi | null>(null);
  protected readonly historial = signal<PedidoResumenDto[]>([]);
  protected readonly totalHistorial = signal(0);
  protected readonly errorHistorial = signal<ErrorApi | null>(null);
  protected readonly columnas = ['pedidoId', 'fecha', 'bodega', 'usuario', 'total', 'estado'];
  protected pagina = 0;

  ngOnInit(): void {
    this.cargar();
  }

  protected cargar(): void {
    this.error.set(null);
    this.clientes.obtener(this.id()).subscribe({
      next: (c) => {
        this.cliente.set(c);
        this.cargarHistorial();
      },
      error: (e: ErrorApi) => this.error.set(e),
    });
  }

  protected cambiarPagina(e: PageEvent): void {
    this.pagina = e.pageIndex;
    this.cargarHistorial();
  }

  private cargarHistorial(): void {
    this.errorHistorial.set(null);
    this.pedidos.listar({ clienteId: this.id(), pagina: this.pagina + 1, tamanoPagina: 10 }).subscribe({
      next: (r) => {
        this.historial.set(r.items);
        this.totalHistorial.set(r.totalRegistros);
      },
      error: (e: ErrorApi) => this.errorHistorial.set(e),
    });
  }
}
