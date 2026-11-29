import { HttpTestingController } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { PedidoDto, StockDto } from '../../core/models/api.models';
import { ConfirmacionService } from '../../core/services/confirmacion.service';
import { CLIENTE_MARIA, PROBLEMA_STOCK, paginado, pedidoBorrador, pedidoFacturado, pedidoReservado, stock } from '../../testing/datos-prueba';
import { ConfirmacionFalsa, proveedoresComunes, texto } from '../../testing/proveedores-prueba';
import { PedidoDetalleComponent } from './pedido-detalle.component';

describe('PedidoDetalleComponent (reserva, stock insuficiente, entrega)', () => {
  let fixture: ComponentFixture<PedidoDetalleComponent>;
  let http: HttpTestingController;
  let confirmacion: ConfirmacionFalsa;

  function iniciar(pedido: PedidoDto, existencias: StockDto = stock(1, 'NOVA-LAP-001', 1, 0)): void {
    TestBed.configureTestingModule({ imports: [PedidoDetalleComponent], providers: proveedoresComunes() });
    fixture = TestBed.createComponent(PedidoDetalleComponent);
    http = TestBed.inject(HttpTestingController);
    confirmacion = TestBed.inject(ConfirmacionService) as unknown as ConfirmacionFalsa;
    fixture.componentRef.setInput('id', pedido.pedidoId);
    fixture.detectChanges();
    http.expectOne(`/api/pedidos/${pedido.pedidoId}`).flush(pedido);
    responderCargaSecundaria(existencias);
  }

  function responderCargaSecundaria(existencias: StockDto): void {
    http.expectOne('/api/clientes/1').flush(CLIENTE_MARIA);
    responderStock(existencias);
  }

  function responderStock(existencias: StockDto): void {
    http.expectOne((r) => r.url === '/api/inventario' && r.params.get('productoId') === '1' && r.params.get('bodegaId') === '1')
      .flush(paginado([existencias]));
    fixture.detectChanges();
  }

  function boton(textoBoton: string): HTMLButtonElement {
    const b = [...(fixture.nativeElement as HTMLElement).querySelectorAll('button, a')].find((e) => texto(e as HTMLElement).includes(textoBoton));
    if (!b) throw new Error(`No existe el botón "${textoBoton}"`);
    return b as HTMLButtonElement;
  }

  afterEach(() => http.verify());

  it('muestra cliente, vendedor, bodega, productos, total y línea de tiempo', () => {
    iniciar(pedidoBorrador());
    const contenido = texto(fixture.nativeElement);
    expect(contenido).toContain('María Andrade');
    expect(contenido).toContain('Andrea Torres');
    expect(contenido).toContain('Bodega Principal');
    expect(contenido).toContain('NOVA-LAP-001');
    expect(contenido).toContain('Registrado (BORRADOR)');
    expect(fixture.nativeElement.querySelector('cn-linea-tiempo-pedido')).not.toBeNull();
  });

  it('4. confirma la reserva: un solo POST aunque se pulse dos veces, muestra RESERVADO y vencimiento', () => {
    iniciar(pedidoBorrador());
    const componente = fixture.componentInstance;
    componente.confirmarReserva();
    componente.confirmarReserva(); // doble clic

    const reservas = http.match((r) => r.method === 'POST' && r.url === '/api/pedidos/4/reservar');
    expect(reservas.length).toBe(1);
    expect(confirmacion.llamadas).toBe(1);
    reservas[0].flush(pedidoReservado(30));
    responderStock(stock(1, 'NOVA-LAP-001', 1, 1));

    const contenido = texto(fixture.nativeElement);
    expect(contenido).toContain('Reservado');
    expect(contenido).toContain('Vigente hasta');
    expect(contenido).toContain('Confirmar pago');
  });

  it('10. actualiza visualmente las existencias consultando de nuevo al servidor tras reservar', () => {
    iniciar(pedidoBorrador(), stock(1, 'NOVA-LAP-001', 1, 0));
    const disponibleAntes = fixture.nativeElement.querySelector('.disponible strong').textContent;
    expect(disponibleAntes).toBe('1');

    fixture.componentInstance.confirmarReserva();
    http.expectOne('/api/pedidos/4/reservar').flush(pedidoReservado());
    responderStock(stock(1, 'NOVA-LAP-001', 1, 1));

    const el: HTMLElement = fixture.nativeElement;
    expect(el.querySelector('.reservado strong')?.textContent).toBe('1');
    expect(el.querySelector('.disponible strong')?.textContent).toBe('0');
  });

  it('5. stock insuficiente: muestra producto, solicitado y disponible; no permite pagar ni modifica el pedido', () => {
    iniciar(pedidoBorrador({ pedidoId: 5 }));
    fixture.componentInstance.confirmarReserva();
    http.expectOne('/api/pedidos/5/reservar').flush(PROBLEMA_STOCK, { status: 409, statusText: 'Conflict' });
    // Tras el 409 se recarga el pedido real (sigue en BORRADOR) y sus existencias.
    http.expectOne('/api/pedidos/5').flush(pedidoBorrador({ pedidoId: 5 }));
    responderCargaSecundaria(stock(1, 'NOVA-LAP-001', 1, 1));

    const el: HTMLElement = fixture.nativeElement;
    const panel = el.querySelector('cn-problema-stock') as HTMLElement;
    expect(panel).not.toBeNull();
    expect(texto(panel)).toContain('NOVA-LAP-001');
    const celdas = [...panel.querySelectorAll('tbody td')].map((c) => texto(c as HTMLElement));
    expect(celdas[1]).toBe('1');
    expect(celdas[2]).toBe('0');
    expect(texto(el)).not.toContain('Confirmar pago');
    expect(texto(el)).toContain('Borrador');
    // No se reintenta la reserva automáticamente.
    http.expectNone((r) => r.method === 'POST');
  });

  it('9. confirma la entrega de un pedido facturado y vuelve a consultar el stock', () => {
    iniciar(pedidoFacturado(), stock(1, 'NOVA-LAP-001', 1, 1));
    expect(boton('Confirmar entrega').disabled).toBeFalse();
    fixture.componentInstance.confirmarEntrega();

    const req = http.expectOne((r) => r.method === 'POST' && r.url === '/api/pedidos/4/entregar');
    req.flush({ ...pedidoFacturado(), estado: 'ENTREGADO', reservas: [{ ...pedidoFacturado().reservas[0], estado: 'CONSUMIDA' }] });
    responderStock(stock(1, 'NOVA-LAP-001', 0, 0));

    const contenido = texto(fixture.nativeElement);
    expect(contenido).toContain('Entregado');
    expect(contenido).toContain('ver Kardex');
  });

  it('no envía nada si el usuario cancela el diálogo', () => {
    iniciar(pedidoBorrador());
    confirmacion.respuesta = false;
    fixture.componentInstance.confirmarCancelacion();
    expect(confirmacion.llamadas).toBe(1);
    http.expectNone((r) => r.method === 'POST');
    expect(texto(fixture.nativeElement)).toContain('Borrador');
  });

  it('muestra 403 como operación no permitida para el rol', () => {
    iniciar(pedidoFacturado());
    fixture.componentInstance.confirmarEntrega();
    http.expectOne('/api/pedidos/4/entregar').flush({ status: 403, title: 'Forbidden' }, { status: 403, statusText: 'Forbidden' });
    responderStock(stock(1, 'NOVA-LAP-001', 1, 1));
    expect(texto(fixture.nativeElement)).toContain('Operación no permitida para su rol');
  });
});
