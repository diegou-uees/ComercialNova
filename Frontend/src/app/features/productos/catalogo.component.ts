import { AfterViewInit, Component, DestroyRef, OnInit, ViewChild, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatSelectModule } from '@angular/material/select';
import { MatSort, MatSortModule } from '@angular/material/sort';
import { MatTableDataSource, MatTableModule } from '@angular/material/table';
import { MatTooltipModule } from '@angular/material/tooltip';
import { RouterLink } from '@angular/router';
import { debounceTime, forkJoin } from 'rxjs';
import { BodegaDto, ProductoDto, StockDto } from '../../core/models/api.models';
import { BodegasService } from '../../core/services/bodegas.service';
import { ErrorApi } from '../../core/services/error-api';
import { EncabezadoPaginaComponent } from '../../shared/components/encabezado-pagina/encabezado-pagina.component';
import { EstadoVacioComponent } from '../../shared/components/estado-vacio/estado-vacio.component';
import { PanelErrorComponent } from '../../shared/components/panel-error/panel-error.component';
import { DineroPipe } from '../../shared/pipes/dinero.pipe';
import { InventarioService } from '../inventario/inventario.service';
import { ProductosService } from './productos.service';

interface FilaCatalogo extends ProductoDto {
  disponible: number;
  porBodega: StockDto[];
}

@Component({
  selector: 'cn-catalogo',
  imports: [
    ReactiveFormsModule, RouterLink, MatTableModule, MatSortModule, MatPaginatorModule, MatFormFieldModule, MatInputModule,
    MatSelectModule, MatIconModule, MatButtonModule, MatTooltipModule, EncabezadoPaginaComponent, PanelErrorComponent,
    EstadoVacioComponent, DineroPipe,
  ],
  templateUrl: './catalogo.component.html',
})
export class CatalogoComponent implements OnInit, AfterViewInit {
  private readonly productos = inject(ProductosService);
  private readonly inventario = inject(InventarioService);
  private readonly bodegasServicio = inject(BodegasService);
  private readonly destroyRef = inject(DestroyRef);

  @ViewChild(MatSort) private sort?: MatSort;

  protected readonly columnas = ['sku', 'nombre', 'categoria', 'precio', 'activo', 'disponible', 'acciones'];
  protected readonly datos = new MatTableDataSource<FilaCatalogo>([]);
  protected readonly total = signal(0);
  protected readonly cargando = signal(false);
  protected readonly error = signal<ErrorApi | null>(null);
  protected readonly bodegas = signal<BodegaDto[]>([]);
  protected readonly categorias = signal<{ id: number; nombre: string }[]>([]);
  private stock: StockDto[] = [];
  protected pagina = 0;
  protected tamano = 20;

  protected readonly filtros = inject(FormBuilder).group({
    texto: [''],
    categoriaId: [null as number | null],
    activo: ['true' as 'todos' | 'true' | 'false'],
    bodegaId: [null as number | null],
  });

  protected readonly nombreBodega = computed(() => {
    const id = this.filtros.controls.bodegaId.value;
    return this.bodegas().find((b) => b.bodegaId === id)?.nombre ?? 'todas las bodegas';
  });

  ngOnInit(): void {
    // Catalogos auxiliares: la API no tiene GET /api/categorias; se derivan de los productos.
    forkJoin({ bodegas: this.bodegasServicio.listar(null), productos: this.productos.todos({}, 5) }).subscribe({
      next: ({ bodegas, productos }) => {
        this.bodegas.set(bodegas);
        const mapa = new Map<number, string>();
        productos.items.forEach((p) => p.categoriaId && p.categoria && mapa.set(p.categoriaId, p.categoria));
        this.categorias.set([...mapa].map(([id, nombre]) => ({ id, nombre })).sort((a, b) => a.nombre.localeCompare(b.nombre)));
      },
    });

    this.filtros.controls.bodegaId.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.cargar(true));
    this.filtros.valueChanges.pipe(debounceTime(350), takeUntilDestroyed(this.destroyRef)).subscribe(() => {
      this.pagina = 0;
      this.cargar(false);
    });
    this.cargar(true);
  }

  ngAfterViewInit(): void {
    if (this.sort) this.datos.sort = this.sort;
  }

  protected cambiarPagina(e: PageEvent): void {
    this.pagina = e.pageIndex;
    this.tamano = e.pageSize;
    this.cargar(false);
  }

  protected cargar(recargarStock: boolean): void {
    const f = this.filtros.getRawValue();
    this.cargando.set(true);
    this.error.set(null);
    forkJoin({
      pagina: this.productos.listar({
        texto: f.texto, categoriaId: f.categoriaId, activo: f.activo === 'todos' ? null : f.activo === 'true',
        pagina: this.pagina + 1, tamanoPagina: this.tamano,
      }),
      stock: recargarStock || !this.stock.length ? this.inventario.stockCompleto({ bodegaId: f.bodegaId }) : [null],
    }).subscribe({
      next: ({ pagina, stock }) => {
        if (stock) this.stock = stock.items;
        this.datos.data = pagina.items.map((p) => {
          const porBodega = this.stock.filter((s) => s.productoId === p.productoId);
          return { ...p, porBodega, disponible: porBodega.reduce((t, s) => t + s.cantidadDisponible, 0) };
        });
        this.total.set(pagina.totalRegistros);
        this.cargando.set(false);
      },
      error: (e: ErrorApi) => {
        this.error.set(e);
        this.cargando.set(false);
      },
    });
  }

  protected detalleBodegas(fila: FilaCatalogo): string {
    return fila.porBodega.map((s) => `${s.bodega}: ${s.cantidadDisponible} disponibles`).join(' · ') || 'Sin existencias registradas';
  }
}
