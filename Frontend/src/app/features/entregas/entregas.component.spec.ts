import { HttpTestingController } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { paginado, pedidoFacturado, stock } from '../../testing/datos-prueba';
import { proveedoresComunes, texto } from '../../testing/proveedores-prueba';
import { EntregasComponent } from './entregas.component';

describe('EntregasComponent (9. confirmación de entrega)', () => {
  let http: HttpTestingController;

  afterEach(() => http.verify());

  it('lista pedidos FACTURADO, entrega, consulta el stock actualizado y ofrece revisar el Kardex', () => {
    TestBed.configureTestingModule({ imports: [EntregasComponent], providers: proveedoresComunes() });
    const fixture = TestBed.createComponent(EntregasComponent);
    http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();

    const lista = http.expectOne((r) => r.url === '/api/pedidos' && r.params.get('estado') === 'FACTURADO');
    const resumen = pedidoFacturado();
    lista.flush(paginado([resumen]));
    fixture.detectChanges();
    expect(texto(fixture.nativeElement)).toContain('Pedido #4');

    fixture.componentInstance.confirmarEntrega(resumen);
    http.expectOne((r) => r.method === 'POST' && r.url === '/api/pedidos/4/entregar').flush({ ...resumen, estado: 'ENTREGADO' });
    http.expectOne((r) => r.url === '/api/inventario' && r.params.get('productoId') === '1').flush(paginado([stock(1, 'NOVA-LAP-001', 0, 0)]));
    http.expectOne((r) => r.url === '/api/pedidos' && r.params.get('estado') === 'FACTURADO').flush(paginado([]));
    fixture.detectChanges();

    const contenido = texto(fixture.nativeElement);
    expect(contenido).toContain('Pedido #4 entregado');
    expect(contenido).toContain('Revisar Kardex');
    expect(fixture.nativeElement.querySelector('.fisico strong').textContent).toBe('0');
  });
});
