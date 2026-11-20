import { AfterViewInit, Component, DestroyRef, OnInit, ViewChild, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatPaginator, MatPaginatorModule } from '@angular/material/paginator';
import { MatSelectModule } from '@angular/material/select';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';
import { MatSort, MatSortModule } from '@angular/material/sort';
import { MatTableDataSource, MatTableModule } from '@angular/material/table';
import { RouterLink } from '@angular/router';
import { environment } from '../../../environments/environment';
import { BodegaDto, StockDto } from '../../core/models/api.models';
import { BodegasService } from '../../core/services/bodegas.service';
import { ErrorApi } from '../../core/services/error-api';
import { EncabezadoPaginaComponent } from '../../shared/components/encabezado-pagina/encabezado-pagina.component';
import { EstadoVacioComponent } from '../../shared/components/estado-vacio/estado-vacio.component';
import { PanelErrorComponent } from '../../shared/components/panel-error/panel-error.component';
import { FechaPipe } from '../../shared/pipes/fecha.pipe';
import { InventarioService } from './inventario.service';

/** Pantalla 7. Muestra v_stock tal como la calcula la base de datos (disponible = fisico - reservado). */
@Component({
  selector: 'cn-existencias',
  imports: [
    ReactiveFormsModule, RouterLink, MatTableModule, MatSortModule, MatPaginatorModule, MatFormFieldModule, MatInputModule,
    MatSelectModule, MatSlideToggleModule, MatIconModule, MatButtonModule, EncabezadoPaginaComponent, PanelErrorComponent,
    EstadoVacioComponent, FechaPipe,
  ],
  templateUrl: './existencias.component.html',
  styleUrl: './existencias.component.scss',
})
export class ExistenciasComponent implements OnInit, AfterViewInit {
  private readonly inventario = inject(InventarioService);
  private readonly bodegasServicio = inject(BodegasService);
  private readonly destroyRef = inject(DestroyRef);

  @ViewChild(MatSort) private sort?: MatSort;
  @ViewChild(MatPaginator) private paginador?: MatPaginator;

  protected readonly umbral = environment.umbralStockBajo;
  protected readonly columnas = ['nombre', 'sku', 'bodega', 'cantidadFisica', 'cantidadReservada', 'cantidadDisponible'];
  protected readonly datos = new MatTableDataSource<StockDto>([]);
  protected readonly bodegas = signal<BodegaDto[]>([]);
  protected readonly cargando = signal(false);
  protected readonly error = signal<ErrorApi | null>(null);
  protected readonly consultadoEn = signal<Date | null>(null);
  protected readonly truncado = signal(false);

  protected readonly filtros = inject(FormBuilder).group({
    texto: [''],
    bodegaId: [null as number | null],
    soloDisponibles: [false],
  });

  ngOnInit(): void {
    this.bodegasServicio.listar(null).subscribe({ next: (b) => this.bodegas.set(b) });
    this.datos.filterPredicate = (fila, texto) => `${fila.sku} ${fila.nombre}`.toLowerCase().includes(texto);
    this.filtros.controls.texto.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((t) => (this.datos.filter = (t ?? '').trim().toLowerCase()));
    this.filtros.controls.bodegaId.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.cargar());
    this.filtros.controls.soloDisponibles.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.cargar());
    this.cargar();
  }

  ngAfterViewInit(): void {
    if (this.sort) this.datos.sort = this.sort;
    if (this.paginador) this.datos.paginator = this.paginador;
  }

  /** Vuelve a consultar al servidor; el stock en pantalla no garantiza disponibilidad futura. */
  cargar(): void {
    const { bodegaId, soloDisponibles } = this.filtros.getRawValue();
    this.cargando.set(true);
    this.error.set(null);
    this.inventario.stockCompleto({ bodegaId, soloDisponibles: soloDisponibles || null }).subscribe({
      next: (r) => {
        this.datos.data = r.items;
        this.truncado.set(r.truncado);
        this.consultadoEn.set(new Date());
        this.cargando.set(false);
      },
      error: (e: ErrorApi) => {
        this.error.set(e);
        this.cargando.set(false);
      },
    });
  }

  protected esBajo(s: StockDto): boolean {
    return s.cantidadDisponible <= this.umbral;
  }
}
