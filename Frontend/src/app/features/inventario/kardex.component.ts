import { HttpClient } from '@angular/common/http';
import { aParametros, urlApi } from '../../core/services/api-url';
import { SesionService } from '../../core/auth/sesion.service';
import { Component, DestroyRef, OnInit, inject, input, numberAttribute, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { RouterLink } from '@angular/router';
import { debounceTime } from 'rxjs';
import { BodegaDto, MovimientoInventarioDto, ProductoDto, TIPOS_MOVIMIENTO, TipoMovimiento } from '../../core/models/api.models';
import { BodegasService } from '../../core/services/bodegas.service';
import { ErrorApi } from '../../core/services/error-api';
import { EncabezadoPaginaComponent } from '../../shared/components/encabezado-pagina/encabezado-pagina.component';
import { EstadoChipComponent } from '../../shared/components/estado-chip/estado-chip.component';
import { EstadoVacioComponent } from '../../shared/components/estado-vacio/estado-vacio.component';
import { PanelErrorComponent } from '../../shared/components/panel-error/panel-error.component';
import { PRESENTACION_MOVIMIENTO } from '../../shared/estados';
import { FechaPipe } from '../../shared/pipes/fecha.pipe';
import { rangoFechas } from '../../shared/validators/validadores';
import { ProductosService } from '../productos/productos.service';
import { finDiaEcuador, inicioDiaEcuador } from './fechas';
import { InventarioService } from './inventario.service';

/** Pantalla 9. Kardex de solo lectura: la interfaz no ofrece ninguna accion de modificacion. */
@Component({
  selector: 'cn-kardex',
  imports: [
    ReactiveFormsModule, RouterLink, MatTableModule, MatPaginatorModule, MatFormFieldModule, MatInputModule, MatSelectModule,
    MatButtonModule, MatIconModule, EncabezadoPaginaComponent, PanelErrorComponent, EstadoChipComponent, EstadoVacioComponent,
    FechaPipe,
  ],
  templateUrl: './kardex.component.html',
})
export class KardexComponent implements OnInit {
  private readonly http = inject(HttpClient);
  protected readonly sesion = inject(SesionService);
  protected exportando = signal(false);
  protected exportar(): void {
    if(this.filtros.invalid || this.exportando()) return;
    const f=this.filtros.getRawValue(); this.exportando.set(true);
    this.http.get(urlApi('/api/inventario/movimientos/csv'),{params:aParametros({...f,desde:inicioDiaEcuador(f.desde),hasta:finDiaEcuador(f.hasta)}),responseType:'blob'}).subscribe({next:b=>{const u=URL.createObjectURL(b);const a=document.createElement('a');a.href=u;a.download='kardex.csv';a.click();setTimeout(()=>URL.revokeObjectURL(u),1000);this.exportando.set(false);},error:()=>{this.exportando.set(false);window.alert('No se pudo exportar. Verifique permisos o reduzca el rango a menos de 10000 movimientos.');}});
  }
  private readonly inventario = inject(InventarioService);
  private readonly productosServicio = inject(ProductosService);
  private readonly bodegasServicio = inject(BodegasService);
  private readonly destroyRef = inject(DestroyRef);

  /** Query params opcionales (?productoId=&pedidoId=) desde otras pantallas. */
  readonly productoId = input(undefined, { transform: (v: unknown) => (v == null || v === '' ? undefined : numberAttribute(v)) });
  readonly pedidoId = input(undefined, { transform: (v: unknown) => (v == null || v === '' ? undefined : numberAttribute(v)) });

  protected readonly tipos = TIPOS_MOVIMIENTO;
  protected readonly presentacion = PRESENTACION_MOVIMIENTO;
  protected readonly columnas = ['fecha', 'producto', 'bodega', 'tipo', 'cantidad', 'pedido', 'usuario', 'referencia', 'motivo'];
  protected readonly movimientos = signal<MovimientoInventarioDto[]>([]);
  protected readonly total = signal(0);
  protected readonly productos = signal<ProductoDto[]>([]);
  protected readonly bodegas = signal<BodegaDto[]>([]);
  protected readonly cargando = signal(false);
  protected readonly error = signal<ErrorApi | null>(null);
  protected pagina = 0;
  protected tamano = 20;

  protected readonly filtros = inject(FormBuilder).group(
    {
      productoId: [null as number | null],
      bodegaId: [null as number | null],
      tipo: [null as TipoMovimiento | null],
      pedidoId: [null as number | null],
      desde: [''],
      hasta: [''],
    },
    { validators: rangoFechas() },
  );

  ngOnInit(): void {
    this.filtros.patchValue({ productoId: this.productoId() ?? null, pedidoId: this.pedidoId() ?? null }, { emitEvent: false });
    this.productosServicio.todos({}, 5).subscribe({ next: (r) => this.productos.set(r.items) });
    this.bodegasServicio.listar(null).subscribe({ next: (b) => this.bodegas.set(b) });
    this.filtros.valueChanges.pipe(debounceTime(300), takeUntilDestroyed(this.destroyRef)).subscribe(() => {
      this.pagina = 0;
      this.cargar();
    });
    this.cargar();
  }

  protected cambiarPagina(e: PageEvent): void {
    this.pagina = e.pageIndex;
    this.tamano = e.pageSize;
    this.cargar();
  }

  protected limpiar(): void {
    this.filtros.reset({ productoId: null, bodegaId: null, tipo: null, pedidoId: null, desde: '', hasta: '' });
  }

  cargar(): void {
    if (this.filtros.invalid) return;
    const f = this.filtros.getRawValue();
    this.cargando.set(true);
    this.error.set(null);
    this.inventario
      .movimientos({
        productoId: f.productoId, bodegaId: f.bodegaId, tipo: f.tipo, pedidoId: f.pedidoId,
        desde: inicioDiaEcuador(f.desde), hasta: finDiaEcuador(f.hasta),
        pagina: this.pagina + 1, tamanoPagina: this.tamano,
      })
      .subscribe({
        next: (r) => {
          this.movimientos.set(r.items);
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
