import { AfterViewInit, Component, DestroyRef, OnInit, ViewChild, inject, signal } from '@angular/core';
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
import { RouterLink } from '@angular/router';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import { ClienteDto } from '../../core/models/api.models';
import { ErrorApi } from '../../core/services/error-api';
import { EncabezadoPaginaComponent } from '../../shared/components/encabezado-pagina/encabezado-pagina.component';
import { EstadoVacioComponent } from '../../shared/components/estado-vacio/estado-vacio.component';
import { PanelErrorComponent } from '../../shared/components/panel-error/panel-error.component';
import { ClientesService } from './clientes.service';

@Component({
  selector: 'cn-clientes-lista',
  imports: [
    ReactiveFormsModule, RouterLink, MatTableModule, MatSortModule, MatPaginatorModule, MatFormFieldModule, MatInputModule,
    MatSelectModule, MatIconModule, MatButtonModule, EncabezadoPaginaComponent, PanelErrorComponent, EstadoVacioComponent,
  ],
  templateUrl: './clientes-lista.component.html',
})
export class ClientesListaComponent implements OnInit, AfterViewInit {
  private readonly servicio = inject(ClientesService);
  private readonly destroyRef = inject(DestroyRef);

  @ViewChild(MatSort) private sort?: MatSort;

  protected readonly columnas = ['identificacion', 'tipoIdentificacion', 'nombreRazonSocial', 'correo', 'telefono', 'activo', 'acciones'];
  protected readonly datos = new MatTableDataSource<ClienteDto>([]);
  protected readonly total = signal(0);
  protected readonly cargando = signal(false);
  protected readonly error = signal<ErrorApi | null>(null);
  protected pagina = 0;
  protected tamano = 20;

  protected readonly filtros = inject(FormBuilder).nonNullable.group({
    texto: [''],
    activo: ['todos' as 'todos' | 'true' | 'false'],
  });

  ngOnInit(): void {
    this.filtros.valueChanges
      .pipe(debounceTime(350), distinctUntilChanged((a, b) => JSON.stringify(a) === JSON.stringify(b)), takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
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

  protected cargar(): void {
    const { texto, activo } = this.filtros.getRawValue();
    this.cargando.set(true);
    this.error.set(null);
    this.servicio
      .listar({ texto, activo: activo === 'todos' ? null : activo === 'true', pagina: this.pagina + 1, tamanoPagina: this.tamano })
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
