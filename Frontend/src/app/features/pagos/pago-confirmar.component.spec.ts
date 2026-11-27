import { HttpTestingController } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { PedidoDto } from '../../core/models/api.models';
import { CLIENTE_MARIA, FACTURA, pedidoBorrador, pedidoReservado } from '../../testing/datos-prueba';
import { proveedoresComunes, texto } from '../../testing/proveedores-prueba';
import { PagoConfirmarComponent } from './pago-confirmar.component';

describe('PagoConfirmarComponent', () => {
  let fixture: ComponentFixture<PagoConfirmarComponent>;
  let http: HttpTestingController;

  function iniciar(pedido: PedidoDto): void {
    TestBed.configureTestingModule({ imports: [PagoConfirmarComponent], providers: proveedoresComunes() });
    fixture = TestBed.createComponent(PagoConfirmarComponent);
    http = TestBed.inject(HttpTestingController);
    fixture.componentRef.setInput('id', pedido.pedidoId);
    fixture.detectChanges();
    http.expectOne(`/api/pedidos/${pedido.pedidoId}`).flush(pedido);
    http.expectOne('/api/clientes/1').flush(CLIENTE_MARIA);
    fixture.detectChanges();
  }

  function botonPagar(): HTMLButtonElement {
    return fixture.nativeElement.querySelector('button[type="submit"]') as HTMLButtonElement;
  }

  afterEach(() => http.verify());

  it('6. paga un pedido reservado vigente con el método elegido y muestra la factura generada', () => {
    iniciar(pedidoReservado(20));
    expect(texto(fixture.nativeElement)).toContain('Reserva activa y completa');
    const componente = fixture.componentInstance;
    componente['formulario'].setValue({ metodo: 'TRANSFERENCIA', referencia: ' TRX-77 ' });
    fixture.detectChanges();
    expect(botonPagar().disabled).toBeFalse();

    componente.pagar();
    componente.pagar(); // doble clic
    const pagos = http.match((r) => r.method === 'POST' && r.url === '/api/pedidos/4/pagar');
    expect(pagos.length).toBe(1);
    expect(pagos[0].request.body).toEqual({ metodo: 'TRANSFERENCIA', referencia: 'TRX-77' });
    pagos[0].flush({ ...FACTURA, pedidoId: 4 });

    // Se vuelve a consultar el pedido para reflejar el estado real.
    http.expectOne('/api/pedidos/4').flush({ ...pedidoReservado(), estado: 'FACTURADO', facturaId: 2 });
    fixture.detectChanges();
    const contenido = texto(fixture.nativeElement);
    expect(contenido).toContain('INT-0000000002');
    expect(contenido).toContain('Ver factura');
  });

  it('7. bloquea el pago de un pedido sin reserva (BORRADOR)', () => {
    iniciar(pedidoBorrador());
    fixture.componentInstance['formulario'].setValue({ metodo: 'EFECTIVO', referencia: '' });
    fixture.detectChanges();
    expect(botonPagar().disabled).toBeTrue();
    expect(texto(fixture.nativeElement)).toContain('no tiene una reserva confirmada');
    fixture.componentInstance.pagar();
    http.expectNone((r) => r.method === 'POST');
  });

  it('7. bloquea el pago si la reserva ya venció según el servidor', () => {
    iniciar(pedidoReservado(-5));
    fixture.componentInstance['formulario'].setValue({ metodo: 'EFECTIVO', referencia: '' });
    fixture.detectChanges();
    expect(botonPagar().disabled).toBeTrue();
    expect(texto(fixture.nativeElement)).toContain('La reserva venció');
  });

  it('informa RESERVA_NO_VIGENTE si el servidor rechaza el pago y recarga el pedido', () => {
    iniciar(pedidoReservado(1));
    fixture.componentInstance['formulario'].setValue({ metodo: 'EFECTIVO', referencia: '' });
    fixture.componentInstance.pagar();
    http.expectOne('/api/pedidos/4/pagar').flush(
      { status: 409, title: 'Conflicto', codigo: 'RESERVA_NO_VIGENTE', detail: 'La reserva del pedido esta incompleta o vencida.' },
      { status: 409, statusText: 'Conflict' },
    );
    http.expectOne('/api/pedidos/4').flush({ ...pedidoReservado(), estado: 'RESERVA_VENCIDA' });
    fixture.detectChanges();
    expect(texto(fixture.nativeElement)).toContain('la reserva ya no está vigente');
  });

  it('exige seleccionar el método de pago', () => {
    iniciar(pedidoReservado());
    fixture.componentInstance.pagar();
    fixture.detectChanges();
    http.expectNone((r) => r.method === 'POST');
    expect(texto(fixture.nativeElement)).toContain('Seleccione el método de pago');
  });
});
