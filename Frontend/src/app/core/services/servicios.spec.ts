import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { calcularVentas } from '../../features/dashboard/dashboard.service';
import { PedidosService } from '../../features/pedidos/pedidos.service';
import { evaluarReservaParaPago, puedeReservar } from '../../features/pedidos/reglas-pedido';
import { paginado, pedidoBorrador, pedidoReservado } from '../../testing/datos-prueba';
import { jwtExpirado, leerPayloadJwt } from '../auth/jwt';
import { PedidoResumenDto } from '../models/api.models';
import { aParametros } from './api-url';
import { recorrerPaginas } from './paginacion';

describe('Servicios y reglas', () => {
  it('PedidosService usa las rutas y verbos reales de la API', () => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    const servicio = TestBed.inject(PedidosService);
    const mock = TestBed.inject(HttpTestingController);

    servicio.listar({ estado: 'RESERVADO', clienteId: null, pagina: 2, tamanoPagina: 50 }).subscribe();
    const lista = mock.expectOne((r) => r.url === '/api/pedidos');
    expect(lista.request.params.keys().sort()).toEqual(['estado', 'pagina', 'tamanoPagina']);
    lista.flush(paginado([]));

    servicio.reservar(3).subscribe();
    servicio.pagar(3, { metodo: 'EFECTIVO', referencia: null }).subscribe();
    servicio.entregar(3).subscribe();
    servicio.cancelar(3).subscribe();
    for (const accion of ['reservar', 'pagar', 'entregar', 'cancelar']) {
      expect(mock.expectOne(`/api/pedidos/3/${accion}`).request.method).toBe('POST');
    }
    mock.verify();
  });

  it('aParametros omite nulos y cadenas vacías', () => {
    const p = aParametros({ texto: '  ', activo: false, categoriaId: null, pagina: 1, x: undefined });
    expect(p.keys()).toEqual(['activo', 'pagina']);
    expect(p.get('activo')).toBe('false');
  });

  it('recorrerPaginas respeta el tope e informa truncado', (done) => {
    const pagina = (n: number) => of({ ...paginado<number>([n], 350, n, 100), totalPaginas: 4 });
    recorrerPaginas(pagina, 2).subscribe((r) => {
      expect(r.items).toEqual([1, 2]);
      expect(r.truncado).toBeTrue();
      done();
    });
  });

  it('evaluarReservaParaPago replica las condiciones de nova.confirmar_pago', () => {
    expect(evaluarReservaParaPago(pedidoReservado(10))).toBe('vigente');
    expect(evaluarReservaParaPago(pedidoReservado(-1))).toBe('vencida');
    expect(evaluarReservaParaPago(pedidoBorrador())).toBe('sin-reserva');
    const incompleta = pedidoReservado(10);
    incompleta.reservas[0].cantidad = 0;
    expect(evaluarReservaParaPago(incompleta)).toBe('incompleta');
  });

  it('no ofrece reservar un pedido RESERVA_VENCIDA mientras el backend no lo permita', () => {
    expect(puedeReservar(pedidoBorrador())).toBeTrue();
    expect(puedeReservar(pedidoBorrador({ estado: 'RESERVA_VENCIDA' }))).toBeFalse();
  });

  it('lee sub y exp del JWT sin validar firma', () => {
    const payload = leerPayloadJwt(['e30', btoa('{"sub":"4","exp":1}'), 'f'].join('.'));
    expect(payload?.sub).toBe('4');
    expect(jwtExpirado(payload!)).toBeTrue();
    expect(leerPayloadJwt('no-es-jwt')).toBeNull();
  });

  it('calcularVentas agrupa por día de Ecuador y suma totales', () => {
    const ahora = new Date('2026-11-19T20:00:00Z');
    const pedidos = [
      { fecha: '2026-11-19T15:00:00Z', total: 100 },
      { fecha: '2026-11-19T03:00:00Z', total: 50 }, // 18/11 22:00 en Ecuador
      { fecha: '2026-11-01T15:00:00Z', total: 999 }, // fuera del período
    ] as PedidoResumenDto[];
    const r = calcularVentas(pedidos, 7, ahora);
    expect(r.total).toBe(150);
    expect(r.serie.length).toBe(7);
    expect(r.serie.find((p) => p.dia === '2026-11-18')?.total).toBe(50);
  });
});
