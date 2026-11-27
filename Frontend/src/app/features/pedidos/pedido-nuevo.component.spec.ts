import { HttpTestingController } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { NotificacionService } from '../../core/services/notificacion.service';
import { CLIENTE_MARIA, PRODUCTO_LAPTOP, PRODUCTO_MOUSE, paginado, pedidoBorrador, stock } from '../../testing/datos-prueba';
import { NotificacionFalsa, proveedoresComunes, texto } from '../../testing/proveedores-prueba';
import { PedidoNuevoComponent } from './pedido-nuevo.component';

describe('PedidoNuevoComponent (registro y validaciones)', () => {
  let fixture: ComponentFixture<PedidoNuevoComponent>;
  let componente: PedidoNuevoComponent;
  let http: HttpTestingController;
  let router: Router;

  beforeEach(() => {
    TestBed.configureTestingModule({ imports: [PedidoNuevoComponent], providers: proveedoresComunes() });
    fixture = TestBed.createComponent(PedidoNuevoComponent);
    componente = fixture.componentInstance;
    http = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
    spyOn(router, 'navigate').and.resolveTo(true);
    fixture.detectChanges();
    http.expectOne((r) => r.url === '/api/bodegas' && r.params.get('activa') === 'true')
      .flush([{ bodegaId: 1, nombre: 'Bodega Principal', ubicacion: 'Guayaquil', activa: true }]);
  });

  afterEach(() => http.verify());

  function agregar(producto = PRODUCTO_MOUSE, disponible = 18): void {
    componente.agregarProducto(producto);
    http.expectOne((r) => r.url === '/api/inventario' && r.params.get('productoId') === String(producto.productoId) && r.params.get('bodegaId') === '1')
      .flush(paginado([stock(producto.productoId, producto.sku, disponible, 0)]));
    fixture.detectChanges();
  }

  it('1. registra un pedido válido enviando solo producto y cantidad (sin precios) y navega al detalle', () => {
    componente['seleccionarCliente'](CLIENTE_MARIA);
    agregar();
    componente.lineas.at(0).controls.cantidad.setValue(2);
    componente.guardar();

    const req = http.expectOne((r) => r.method === 'POST' && r.url === '/api/pedidos');
    expect(req.request.body).toEqual({ clienteId: 1, bodegaId: 1, observaciones: null, lineas: [{ productoId: 5, cantidad: 2 }] });
    expect(JSON.stringify(req.request.body)).not.toContain('precio');
    req.flush(pedidoBorrador({ pedidoId: 6 }));

    expect(router.navigate).toHaveBeenCalledWith(['/pedidos', 6]);
    const notificacion = TestBed.inject(NotificacionService) as unknown as NotificacionFalsa;
    expect(notificacion.mensajes[0].texto).toContain('BORRADOR');
  });

  it('calcula el subtotal estimado con precios del catálogo', () => {
    agregar(PRODUCTO_MOUSE);
    agregar(PRODUCTO_LAPTOP, 1);
    componente.lineas.at(0).controls.cantidad.setValue(2);
    fixture.detectChanges();
    expect(componente['subtotalEstimado']()).toBeCloseTo(2 * 19.5 + 799, 2);
  });

  it('2. rechaza cantidades inválidas sin llamar a la API', () => {
    componente['seleccionarCliente'](CLIENTE_MARIA);
    agregar();
    const cantidad = componente.lineas.at(0).controls.cantidad;

    for (const [valor, error] of [[0, 'positivo'], [-3, 'positivo'], [1.5, 'entero'], [10001, 'maximo']] as const) {
      cantidad.setValue(valor);
      expect(cantidad.hasError(error)).withContext(`valor ${valor}`).toBeTrue();
    }
    componente.guardar();
    http.expectNone((r) => r.method === 'POST');
  });

  it('2. exige cliente y al menos una línea', () => {
    componente.guardar();
    fixture.detectChanges();
    http.expectNone((r) => r.method === 'POST');
    expect(texto(fixture.nativeElement)).toContain('Seleccione un cliente de la lista');
    expect(componente.lineas.hasError('sinLineas')).toBeTrue();
  });

  it('no duplica un producto ya agregado (UNIQUE pedido_id, producto_id)', () => {
    agregar();
    componente.agregarProducto(PRODUCTO_MOUSE);
    expect(componente.lineas.length).toBe(1);
    const notificacion = TestBed.inject(NotificacionService) as unknown as NotificacionFalsa;
    expect(notificacion.mensajes.some((m) => m.tipo === 'advertencia')).toBeTrue();
  });

  it('conserva los datos y marca el campo cuando el servidor responde 400', () => {
    componente['seleccionarCliente'](CLIENTE_MARIA);
    agregar();
    componente.guardar();
    http.expectOne((r) => r.method === 'POST').flush(
      { title: 'Datos invalidos', status: 400, codigo: 'VALIDACION', errors: { 'Lineas[0].Cantidad': ['La cantidad debe ser mayor que cero.'] } },
      { status: 400, statusText: 'Bad Request' },
    );
    fixture.detectChanges();

    expect(componente.lineas.length).toBe(1);
    expect(componente['clienteSeleccionado']()).toEqual(CLIENTE_MARIA);
    expect(componente.lineas.at(0).controls.cantidad.getError('servidor')).toBe('La cantidad debe ser mayor que cero.');
    expect(componente['procesando']()).toBeFalse();
  });

  it('bloquea el doble envío mientras espera la respuesta', () => {
    componente['seleccionarCliente'](CLIENTE_MARIA);
    agregar();
    componente.guardar();
    componente.guardar();
    const solicitudes = http.match((r) => r.method === 'POST');
    expect(solicitudes.length).toBe(1);
    solicitudes[0].flush(pedidoBorrador({ pedidoId: 7 }));
  });
});
