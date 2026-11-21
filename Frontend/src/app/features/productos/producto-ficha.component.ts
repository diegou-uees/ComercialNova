import { Component, OnInit, inject, input, numberAttribute, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatTableModule } from '@angular/material/table';
import { RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { MovimientoInventarioDto, ProductoDto, StockDto } from '../../core/models/api.models';
import { ErrorApi } from '../../core/services/error-api';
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
    RouterLink, MatTableModule, MatButtonModule, MatIconModule, EncabezadoPaginaComponent, PanelErrorComponent,
    CantidadesStockComponent, EstadoChipComponent, EstadoVacioComponent, DineroPipe, FechaPipe,
  ],
  templateUrl: './producto-ficha.component.html',
})
export class ProductoFichaComponent implements OnInit {
  private readonly productos = inject(ProductosService);
  private readonly inventario = inject(InventarioService);

  readonly id = input.required({ transform: numberAttribute });

  protected readonly producto = signal<ProductoDto | null>(null);
  protected readonly stock = signal<StockDto[]>([]);
  protected readonly movimientos = signal<MovimientoInventarioDto[]>([]);
  protected readonly error = signal<ErrorApi | null>(null);
  protected readonly columnasMov = ['fecha', 'tipo', 'cantidad', 'bodega', 'pedido', 'usuario', 'referencia'];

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
}
