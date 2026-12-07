import { Component, OnInit, computed, inject, input, numberAttribute, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatTableModule } from '@angular/material/table';
import { RouterLink } from '@angular/router';
import { finalize, forkJoin } from 'rxjs';
import { SesionService } from '../../core/auth/sesion.service';
import { MovimientoInventarioDto, ProductoDto, StockDto } from '../../core/models/api.models';
import { ErrorApi } from '../../core/services/error-api';
import { NotificacionService } from '../../core/services/notificacion.service';
import { CantidadesStockComponent } from '../../shared/components/cantidades-stock/cantidades-stock.component';
import { EncabezadoPaginaComponent } from '../../shared/components/encabezado-pagina/encabezado-pagina.component';
import { EstadoChipComponent } from '../../shared/components/estado-chip/estado-chip.component';
import { EstadoVacioComponent } from '../../shared/components/estado-vacio/estado-vacio.component';
import { PanelErrorComponent } from '../../shared/components/panel-error/panel-error.component';
import { DineroPipe } from '../../shared/pipes/dinero.pipe';
import { FechaPipe } from '../../shared/pipes/fecha.pipe';
import { InventarioService } from '../inventario/inventario.service';
import { ProductosService } from './productos.service';

@Component({
  selector: 'cn-producto-ficha',
  imports: [
    RouterLink, ReactiveFormsModule, MatTableModule, MatButtonModule, MatIconModule, MatFormFieldModule, MatInputModule,
    MatCheckboxModule, EncabezadoPaginaComponent, PanelErrorComponent,
    CantidadesStockComponent, EstadoChipComponent, EstadoVacioComponent, DineroPipe, FechaPipe,
  ],
  templateUrl: './producto-ficha.component.html',
  styles: [`
    .form-producto { display: flex; flex-direction: column; gap: 4px; }
    .acciones-form { display: flex; gap: 8px; margin-top: 8px; }
    .cn-alerta-conflicto { background: var(--cn-advertencia-fondo); border-left: 4px solid var(--cn-advertencia); border-radius: 6px; padding: 12px; margin: 8px 0; }
    .cn-alerta-conflicto p { margin: 6px 0 10px; }
  `],
})
export class ProductoFichaComponent implements OnInit {
  private readonly productos = inject(ProductosService);
  private readonly inventario = inject(InventarioService);
  private readonly sesion = inject(SesionService);
  private readonly notificacion = inject(NotificacionService);
  private readonly fb = inject(NonNullableFormBuilder);

  readonly id = input.required({ transform: numberAttribute });

  protected readonly producto = signal<ProductoDto | null>(null);
  protected readonly stock = signal<StockDto[]>([]);
  protected readonly movimientos = signal<MovimientoInventarioDto[]>([]);
  protected readonly error = signal<ErrorApi | null>(null);
  protected readonly columnasMov = ['fecha', 'tipo', 'cantidad', 'bodega', 'pedido', 'usuario', 'referencia'];

  /** La API autoriza la edicion a ADMINISTRADOR y BODEGUERO; aqui solo se oculta el boton. */
  protected readonly puedeEditar = computed(() => ['ADMINISTRADOR', 'BODEGUERO'].includes(this.sesion.rol()));
  protected readonly editando = signal(false);
  protected readonly guardando = signal(false);
  /** Version que se leyo al abrir el formulario: viaja en el PUT para el control optimista. */
  protected readonly versionEditada = signal(0);
  protected readonly errorGuardar = signal<ErrorApi | null>(null);
  protected readonly form = this.fb.group({
    nombre: ['', [Validators.required, Validators.maxLength(200)]],
    descripcion: ['', Validators.maxLength(2000)],
    precio: [0, [Validators.required, Validators.min(0), Validators.max(999999999999.99)]],
    activo: [true],
  });

  ngOnInit(): void {
    this.cargar();
  }

  protected cargar(): void {
    this.error.set(null);
    forkJoin({
      producto: this.productos.obtener(this.id()),
      stock: this.inventario.stock({ productoId: this.id(), tamanoPagina: 100 }),
      movimientos: this.inventario.movimientos({ productoId: this.id(), tamanoPagina: 10 }),
    }).subscribe({
      next: (r) => {
        this.producto.set(r.producto);
        this.stock.set(r.stock.items);
        this.movimientos.set(r.movimientos.items);
      },
      error: (e: ErrorApi) => this.error.set(e),
    });
  }

  protected editar(): void {
    const p = this.producto();
    if (!p) return;
    this.form.reset({ nombre: p.nombre, descripcion: p.descripcion ?? '', precio: p.precio, activo: p.activo });
    this.versionEditada.set(p.version);
    this.errorGuardar.set(null);
    this.editando.set(true);
  }

  protected cancelar(): void {
    this.editando.set(false);
    this.errorGuardar.set(null);
  }

  protected guardar(): void {
    if (this.form.invalid || this.guardando()) {
      this.form.markAllAsTouched();
      return;
    }
    const v = this.form.getRawValue();
    this.guardando.set(true);
    this.errorGuardar.set(null);
    this.productos.actualizar(this.id(), {
      nombre: v.nombre.trim(),
      descripcion: v.descripcion.trim() || null,
      precio: Number(v.precio),
      activo: v.activo,
      version: this.versionEditada(),
    }).pipe(finalize(() => this.guardando.set(false))).subscribe({
      next: (actualizado) => {
        this.producto.set(actualizado);
        this.editando.set(false);
        this.notificacion.exito(`Producto guardado. Versión ${actualizado.version}.`);
      },
      error: (e: ErrorApi) => this.errorGuardar.set(e),
    });
  }

  /** Tras un 409 VERSION_DESACTUALIZADA: trae los datos que guardo el otro usuario y reabre el formulario con ellos. */
  protected cargarVersionActual(): void {
    this.productos.obtener(this.id()).subscribe({
      next: (p) => {
        this.producto.set(p);
        this.editar();
        this.notificacion.advertencia(`Se cargó la versión ${p.version}, guardada por otro usuario. Revise y vuelva a aplicar sus cambios.`);
      },
      error: (e: ErrorApi) => this.errorGuardar.set(e),
    });
  }
}
