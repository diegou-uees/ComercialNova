import { Component, DestroyRef, ElementRef, OnInit, computed, inject, input, numberAttribute, signal, viewChildren } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormArray, FormBuilder, FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatAutocompleteModule, MatAutocompleteSelectedEvent } from '@angular/material/autocomplete';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatTooltipModule } from '@angular/material/tooltip';
import { Router, RouterLink } from '@angular/router';
import { Observable, catchError, debounceTime, distinctUntilChanged, filter, forkJoin, map, of, startWith, switchMap } from 'rxjs';
import { BodegaDto, ClienteDto, CrearPedidoRequest, ProductoDto } from '../../core/models/api.models';
import { BodegasService } from '../../core/services/bodegas.service';
import { ErrorApi } from '../../core/services/error-api';
import { NotificacionService } from '../../core/services/notificacion.service';
import { EncabezadoPaginaComponent } from '../../shared/components/encabezado-pagina/encabezado-pagina.component';
import { OcupadoDirective } from '../../shared/directives/ocupado.directive';
import { SoloEnterosDirective } from '../../shared/directives/solo-enteros.directive';
import { DineroPipe } from '../../shared/pipes/dinero.pipe';
import { enteroPositivo, mensajeValidacion, minimoLineas, sinProductosRepetidos } from '../../shared/validators/validadores';
import { ClientesService } from '../clientes/clientes.service';
import { InventarioService } from '../inventario/inventario.service';
import { ProductosService } from '../productos/productos.service';
import { PedidosService } from './pedidos.service';

export type GrupoLinea = FormGroup<{
  productoId: FormControl<number>;
  sku: FormControl<string>;
  nombre: FormControl<string>;
  precio: FormControl<number>;
  cantidad: FormControl<number | null>;
}>;

/**
 * Pantalla 11. Registrar un pedido en BORRADOR. No reserva ni descuenta inventario.
 * Los precios mostrados son referenciales: el servidor toma el precio vigente de nova.producto al guardar.
 */
@Component({
  selector: 'cn-pedido-nuevo',
  imports: [
    ReactiveFormsModule, RouterLink, MatFormFieldModule, MatInputModule, MatSelectModule, MatAutocompleteModule, MatButtonModule,
    MatIconModule, MatTooltipModule, EncabezadoPaginaComponent, DineroPipe, SoloEnterosDirective, OcupadoDirective,
  ],
  templateUrl: './pedido-nuevo.component.html',
  styleUrl: './pedido-nuevo.component.scss',
})
export class PedidoNuevoComponent implements OnInit {
  private readonly fb = inject(FormBuilder).nonNullable;
  private readonly clientes = inject(ClientesService);
  private readonly productos = inject(ProductosService);
  private readonly inventario = inject(InventarioService);
  private readonly bodegasServicio = inject(BodegasService);
  private readonly pedidos = inject(PedidosService);
  private readonly notificacion = inject(NotificacionService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly camposCantidad = viewChildren<ElementRef<HTMLInputElement>>('campoCantidad');

  /** Query params opcionales: ?clienteId= preselecciona; ?desde=<pedidoId> copia las lineas de otro pedido. */
  readonly clienteId = input(undefined, { transform: (v: unknown) => (v == null || v === '' ? undefined : numberAttribute(v)) });
  readonly desde = input(undefined, { transform: (v: unknown) => (v == null || v === '' ? undefined : numberAttribute(v)) });

  protected readonly mensajeValidacion = mensajeValidacion;
  protected readonly bodegas = signal<BodegaDto[]>([]);
  protected readonly clienteSeleccionado = signal<ClienteDto | null>(null);
  protected readonly disponibles = signal<Record<number, number | null>>({});
  protected readonly procesando = signal(false);
  protected readonly erroresServidor = signal<string[]>([]);
  protected readonly intentoGuardar = signal(false);
  protected readonly origenCopia = signal<number | null>(null);

  protected readonly busquedaCliente = new FormControl<string | ClienteDto>('', { nonNullable: true });
  protected readonly busquedaProducto = new FormControl<string | ProductoDto>('', { nonNullable: true });

  protected readonly formulario = this.fb.group({
    bodegaId: this.fb.control<number | null>(null, Validators.required),
    observaciones: this.fb.control('', Validators.maxLength(1000)),
    lineas: this.fb.array<GrupoLinea>([], [minimoLineas(1), sinProductosRepetidos()]),
  });

  get lineas(): FormArray<GrupoLinea> {
    return this.formulario.controls.lineas;
  }

  protected readonly sugerenciasClientes = toSignal(this.buscar(this.busquedaCliente, (t) =>
    this.clientes.listar({ texto: t, activo: true, tamanoPagina: 10 }).pipe(map((r) => r.items))), { initialValue: [] as ClienteDto[] });

  protected readonly sugerenciasProductos = toSignal(this.buscar(this.busquedaProducto, (t) =>
    this.productos.listar({ texto: t, activo: true, tamanoPagina: 10 }).pipe(map((r) => r.items))), { initialValue: [] as ProductoDto[] });

  private readonly valoresLineas = toSignal(this.lineas.valueChanges.pipe(startWith(this.lineas.getRawValue())), { initialValue: [] });

  /** Total estimado con precios de catalogo. El impuesto y el total definitivos los calcula el servidor. */
  protected readonly subtotalEstimado = computed(() =>
    (this.valoresLineas() as { precio?: number; cantidad?: number | null }[]).reduce(
      (t, l) => t + (l.precio ?? 0) * (Number.isInteger(l.cantidad) && (l.cantidad ?? 0) > 0 ? (l.cantidad as number) : 0), 0),
  );

  ngOnInit(): void {
    this.bodegasServicio.activas().subscribe({
      next: (b) => {
        this.bodegas.set(b);
        if (!this.formulario.controls.bodegaId.value && b.length === 1) this.formulario.controls.bodegaId.setValue(b[0].bodegaId);
      },
    });
    this.formulario.controls.bodegaId.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.actualizarDisponibles());

    const clienteId = this.clienteId();
    if (clienteId) this.clientes.obtener(clienteId).subscribe({ next: (c) => c.activo && this.seleccionarCliente(c) });
    const desde = this.desde();
    if (desde) this.copiarDesde(desde);
  }

  protected mostrarCliente = (c: ClienteDto | string | null): string =>
    typeof c === 'string' ? c : c ? `${c.nombreRazonSocial} · ${c.identificacion}` : '';

  protected mostrarProducto = (p: ProductoDto | string | null): string => (typeof p === 'string' ? p : p ? `${p.sku} · ${p.nombre}` : '');

  protected alSeleccionarCliente(e: MatAutocompleteSelectedEvent): void {
    this.seleccionarCliente(e.option.value as ClienteDto);
  }

  protected quitarCliente(): void {
    this.clienteSeleccionado.set(null);
    this.busquedaCliente.setValue('');
  }

  protected alSeleccionarProducto(e: MatAutocompleteSelectedEvent): void {
    this.agregarProducto(e.option.value as ProductoDto);
    this.busquedaProducto.setValue('');
  }

  /** Agrega un producto al detalle. Si ya existe no se duplica (UNIQUE pedido_id, producto_id): se enfoca su cantidad. */
  agregarProducto(p: ProductoDto, cantidad = 1): void {
    const indice = this.lineas.controls.findIndex((l) => l.controls.productoId.value === p.productoId);
    if (indice >= 0) {
      this.notificacion.advertencia(`${p.sku} ya está en el detalle. Ajuste su cantidad.`);
      queueMicrotask(() => this.camposCantidad()[indice]?.nativeElement.focus());
      return;
    }
    this.lineas.push(
      this.fb.group({
        productoId: this.fb.control(p.productoId),
        sku: this.fb.control(p.sku),
        nombre: this.fb.control(p.nombre),
        precio: this.fb.control(p.precio),
        cantidad: new FormControl<number | null>(cantidad, [Validators.required, enteroPositivo()]),
      }),
    );
    this.actualizarDisponibles([p.productoId]);
  }

  protected eliminarLinea(indice: number): void {
    this.lineas.removeAt(indice);
  }

  protected disponibleDe(productoId: number): number | null | undefined {
    return this.disponibles()[productoId];
  }

  guardar(): void {
    if (this.procesando()) return;
    this.intentoGuardar.set(true);
    this.erroresServidor.set([]);
    this.formulario.markAllAsTouched();
    const cliente = this.clienteSeleccionado();
    if (!cliente || this.formulario.invalid) return;

    const valor = this.formulario.getRawValue();
    const solicitud: CrearPedidoRequest = {
      clienteId: cliente.clienteId,
      bodegaId: valor.bodegaId as number,
      observaciones: valor.observaciones.trim() || null,
      // Solo producto y cantidad: el cliente nunca envia precios.
      lineas: valor.lineas.map((l) => ({ productoId: l.productoId, cantidad: Number(l.cantidad) })),
    };

    this.procesando.set(true);
    this.pedidos.crear(solicitud).subscribe({
      next: (pedido) => {
        this.procesando.set(false);
        this.notificacion.exito(`Pedido #${pedido.pedidoId} registrado en BORRADOR. Aún no reserva inventario.`);
        void this.router.navigate(['/pedidos', pedido.pedidoId]);
      },
      error: (e: ErrorApi) => {
        this.procesando.set(false);
        this.aplicarErroresServidor(e);
      },
    });
  }

  /** Lleva los errores 400/409 del servidor al formulario sin perder los datos ingresados. */
  private aplicarErroresServidor(e: ErrorApi): void {
    const generales: string[] = [];
    for (const [clave, mensajes] of Object.entries(e.erroresValidacion)) {
      const coincidencia = /^\$?\.?lineas\[(\d+)\]\.(\w+)$/i.exec(clave);
      const control = coincidencia ? this.lineas.at(Number(coincidencia[1]))?.get(coincidencia[2].charAt(0).toLowerCase() + coincidencia[2].slice(1)) : null;
      if (control) control.setErrors({ servidor: mensajes.join(' ') });
      else generales.push(...mensajes);
    }
    if (!generales.length && !Object.keys(e.erroresValidacion).length) generales.push(e.mensaje);
    this.erroresServidor.set(generales);
  }

  private seleccionarCliente(c: ClienteDto): void {
    this.clienteSeleccionado.set(c);
    this.busquedaCliente.setValue(c, { emitEvent: false });
  }

  private copiarDesde(pedidoId: number): void {
    this.pedidos.obtener(pedidoId).pipe(
      switchMap((p) => forkJoin({
        pedido: of(p),
        cliente: this.clientes.obtener(p.clienteId).pipe(catchError(() => of(null))),
        // Precio vigente: el del pedido original puede estar desactualizado.
        productos: forkJoin(p.detalles.map((d) => this.productos.obtener(d.productoId).pipe(catchError(() => of(null))))),
      })),
    ).subscribe({
      next: ({ pedido, cliente, productos }) => {
        this.origenCopia.set(pedido.pedidoId);
        if (cliente?.activo) this.seleccionarCliente(cliente);
        this.formulario.controls.bodegaId.setValue(pedido.bodegaId);
        pedido.detalles.forEach((d, i) => {
          const actual = productos[i];
          if (actual?.activo) this.agregarProducto(actual, d.cantidad);
        });
      },
      error: (e: ErrorApi) => this.notificacion.error(`No se pudo copiar el pedido #${pedidoId}: ${e.mensaje}`),
    });
  }

  /** Disponible informativo por linea en la bodega elegida (no garantiza la reserva). */
  private actualizarDisponibles(ids?: number[]): void {
    const bodegaId = this.formulario.controls.bodegaId.value;
    const productoIds = ids ?? this.lineas.controls.map((l) => l.controls.productoId.value);
    if (!bodegaId || !productoIds.length) return;
    forkJoin(productoIds.map((id) => this.inventario.stock({ productoId: id, bodegaId, tamanoPagina: 1 }).pipe(
      map((r) => [id, r.items[0]?.cantidadDisponible ?? 0] as const),
      catchError(() => of([id, null] as const)),
    ))).subscribe((pares) => this.disponibles.update((d) => ({ ...d, ...Object.fromEntries(pares) })));
  }

  private buscar<T>(control: FormControl<string | T>, consulta: (texto: string) => Observable<T[]>): Observable<T[]> {
    return control.valueChanges.pipe(
      filter((v): v is string => typeof v === 'string'),
      map((v) => v.trim()),
      debounceTime(300),
      distinctUntilChanged(),
      switchMap((t) => (t.length < 2 ? of([] as T[]) : consulta(t).pipe(catchError(() => of([] as T[]))))),
    );
  }
}
