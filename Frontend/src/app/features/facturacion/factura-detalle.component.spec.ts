import { HttpTestingController } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { FACTURA } from '../../testing/datos-prueba';
import { proveedoresComunes, texto } from '../../testing/proveedores-prueba';
import { FacturaDetalleComponent } from './factura-detalle.component';

describe('FacturaDetalleComponent (8. consulta de factura)', () => {
  let http: HttpTestingController;

  function crear(entrada: 'id' | 'pedidoId', valor: string) {
    TestBed.configureTestingModule({ imports: [FacturaDetalleComponent], providers: proveedoresComunes() });
    const fixture = TestBed.createComponent(FacturaDetalleComponent);
    http = TestBed.inject(HttpTestingController);
    fixture.componentRef.setInput(entrada, valor);
    fixture.detectChanges();
    return fixture;
  }

  afterEach(() => http.verify());

  it('muestra número, cliente, pedido, líneas, impuestos, total y aviso de documento interno', () => {
    const fixture = crear('id', '2');
    http.expectOne('/api/facturas/2').flush(FACTURA);
    fixture.detectChanges();
    const contenido = texto(fixture.nativeElement);
    expect(contenido).toContain('INT-0000000002');
    expect(contenido).toContain('José Paredes');
    expect(contenido).toContain('#2');
    expect(contenido).toContain('NOVA-MON-001');
    expect(contenido).toContain('Impuestos');
    expect(contenido).toContain('No es un comprobante electronico autorizado por el SRI');
    expect(contenido).not.toMatch(/factura electr[oó]nica autorizada/i);
  });

  it('consulta por pedido e informa cuando el pedido aún no tiene factura (404)', () => {
    const fixture = crear('pedidoId', '3');
    http.expectOne('/api/facturas/pedido/3').flush({ status: 404, title: 'Recurso no encontrado', detail: 'Factura del pedido 3 no existe.', codigo: 'NO_ENCONTRADO' }, { status: 404, statusText: 'Not Found' });
    fixture.detectChanges();
    expect(texto(fixture.nativeElement)).toContain('El pedido no tiene factura');
  });
});
