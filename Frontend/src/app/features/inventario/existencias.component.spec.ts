import { HttpTestingController } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { paginado, stock } from '../../testing/datos-prueba';
import { proveedoresComunes, texto } from '../../testing/proveedores-prueba';
import { ExistenciasComponent } from './existencias.component';

describe('ExistenciasComponent (3. consulta de existencias)', () => {
  let fixture: ComponentFixture<ExistenciasComponent>;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ imports: [ExistenciasComponent], providers: proveedoresComunes() });
    fixture = TestBed.createComponent(ExistenciasComponent);
    http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/bodegas').flush([]);
    http.expectOne((r) => r.url === '/api/inventario' && r.params.get('tamanoPagina') === '100')
      .flush(paginado([stock(1, 'NOVA-LAP-001', 1, 1), stock(3, 'NOVA-MON-001', 8, 2)], 2, 1, 100));
    fixture.detectChanges();
  });

  afterEach(() => http.verify());

  it('muestra físico, reservado y disponible en columnas distintas con los valores del servidor', () => {
    const filas = [...fixture.nativeElement.querySelectorAll('tr.mat-mdc-row')] as HTMLElement[];
    expect(filas.length).toBe(2);
    const laptop = filas.find((f) => texto(f).includes('NOVA-LAP-001'))!;
    expect(texto(laptop.querySelector('.col-fisico')!)).toBe('1');
    expect(texto(laptop.querySelector('.col-reservado')!)).toBe('1');
    expect(texto(laptop.querySelector('.col-disponible')!)).toContain('0');
    expect(texto(laptop.querySelector('.col-disponible')!)).toContain('Sin stock');
    const monitor = filas.find((f) => texto(f).includes('NOVA-MON-001'))!;
    expect(texto(monitor.querySelector('.col-disponible')!)).toBe('6');
  });

  it('10. "Actualizar" vuelve a consultar el servidor y refleja el nuevo disponible', () => {
    fixture.componentInstance.cargar();
    http.expectOne((r) => r.url === '/api/inventario').flush(paginado([stock(1, 'NOVA-LAP-001', 5, 0)]));
    fixture.detectChanges();
    const fila = fixture.nativeElement.querySelector('tr.mat-mdc-row') as HTMLElement;
    expect(texto(fila.querySelector('.col-disponible')!)).toBe('5');
  });

  it('envía el filtro soloDisponibles al servidor', () => {
    fixture.componentInstance['filtros'].controls.soloDisponibles.setValue(true);
    const req = http.expectOne((r) => r.url === '/api/inventario');
    expect(req.request.params.get('soloDisponibles')).toBe('true');
    req.flush(paginado([]));
  });
});
