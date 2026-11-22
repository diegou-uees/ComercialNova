import { AfterViewInit, Component, DestroyRef, OnInit, ViewChild, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatMenuModule } from '@angular/material/menu';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatSelectModule } from '@angular/material/select';
import { MatSort, MatSortModule } from '@angular/material/sort';
import { MatTableDataSource, MatTableModule } from '@angular/material/table';
import { RouterLink } from '@angular/router';
import { debounceTime } from 'rxjs';
import { BodegaDto, ESTADOS_PEDIDO, EstadoPedido, PedidoResumenDto } from '../../core/models/api.models';
import { BodegasService } from '../../core/services/bodegas.service';
import { ErrorApi } from '../../core/services/error-api';
import { EncabezadoPaginaComponent } from '../../shared/components/encabezado-pagina/encabezado-pagina.component';
import { EstadoChipComponent } from '../../shared/components/estado-chip/estado-chip.component';
import { EstadoVacioComponent } from '../../shared/components/estado-vacio/estado-vacio.component';
import { PanelErrorComponent } from '../../shared/components/panel-error/panel-error.component';
import { PRESENTACION_PEDIDO } from '../../shared/estados';
import { DineroPipe } from '../../shared/pipes/dinero.pipe';
import { FechaPipe } from '../../shared/pipes/fecha.pipe';
import { rangoFechas } from '../../shared/validators/validadores';
import { finDiaEcuador, inicioDiaEcuador } from '../inventario/fechas';
import { PedidosService } from './pedidos.service';

@Component({
  selector: 'cn-pedidos-lista',
  imports: [
    ReactiveFormsModule, RouterLink, MatTableModule, MatSortModule, MatPaginatorModule, MatFormFieldModule, MatInputModule,
    MatSelectModule, MatMenuModule, MatIconModule, MatButtonModule, EncabezadoPaginaComponent, PanelErrorComponent,
    EstadoChipComponent, EstadoVacioComponent, DineroPipe, FechaPipe,
  ],
  templateUrl: './pedidos-lista.component.html',
})
export class PedidosListaComponent implements OnInit, AfterViewInit {
  private readonly pedidos = inject(PedidosService);
  private readonly bodegasServicio = inject(BodegasService);
  private readonly destroyRef = inject(DestroyRef);

  @ViewChild(MatSort) private sort?: MatSort;

  // PAGADO es transitorio en el backend; se conserva en el filtro porque es un valor valido del CHECK.
  protected readonly estados = ESTADOS_PEDIDO;
  protected readonly presentacion = PRESENTACION_PEDIDO;
  protected readonly columnas = ['pedidoId', 'cliente', 'fecha', 'usuario', 'bodega', 'total', 'estado', 'acciones'];
  protected readonly datos = new MatTableDataSource<PedidoResumenDto>([]);
  protected readonly total = signal(0);
  protected readonly bodegas = signal<BodegaDto[]>([]);
  protected readonly cargando = signal(false);
  protected readonly error = signal<ErrorApi | null>(null);
  protected pagina = 0;
  protected tamano = 20;

  protected readonly filtros = inject(FormBuilder).group(
    { estado: [null as EstadoPedido | null], bodegaId: [null as number | null], desde: [''], hasta: [''] },
    { validators: rangoFechas() },
  );

  ngOnInit(): void {
    this.bodegasServicio.listar(null).subscribe({ next: (b) => this.bodegas.set(b) });
    this.filtros.valueChanges.pipe(debounceTime(250), takeUntilDestroyed(this.destroyRef)).subscribe(() => {
      this.pagina = 0;
      this.cargar();
    });
    this.cargar();
  }

  ngAfterViewInit(): void {
    if (this.sort) this.datos.sort = this.sort;
  }

  protected cambiarPagina(e: PageEvent): void {
    this.pagina = e.pageIndex;
    this.tamano = e.pageSize;
    this.cargar();
  }

  cargar(): void {
    if (this.filtros.invalid) return;
    const f = this.filtros.getRawValue();
    this.cargando.set(true);
    this.error.set(null);
    this.pedidos
      .listar({
        estado: f.estado, bodegaId: f.bodegaId, desde: inicioDiaEcuador(f.desde), hasta: finDiaEcuador(f.hasta),
        pagina: this.pagina + 1, tamanoPagina: this.tamano,
      })
      .subscribe({
        next: (r) => {
          this.datos.data = r.items;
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
