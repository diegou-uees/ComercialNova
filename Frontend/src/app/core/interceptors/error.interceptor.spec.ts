import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { NotificacionFalsa } from '../../testing/proveedores-prueba';
import { SesionService } from '../auth/sesion.service';
import { contextoSilencioso } from '../services/contexto-http';
import { ErrorApi } from '../services/error-api';
import { NotificacionService } from '../services/notificacion.service';
import { authInterceptor } from './auth.interceptor';
import { errorInterceptor } from './error.interceptor';

describe('Interceptores HTTP (11. manejo de errores)', () => {
  let http: HttpClient;
  let mock: HttpTestingController;
  let notificacion: NotificacionFalsa;
  let sesion: SesionService;
  let router: Router;

  // JWT sin firma valida: suficiente para el lado cliente (la API valida la firma).
  const token = ['e30', btoa(JSON.stringify({ sub: '2', exp: Math.floor(Date.now() / 1000) + 3600 })).replace(/=+$/, ''), 'firma'].join('.');

  beforeEach(() => {
    sessionStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor, errorInterceptor])),
        provideHttpClientTesting(),
        provideRouter([]),
        { provide: NotificacionService, useClass: NotificacionFalsa },
      ],
    });
    http = TestBed.inject(HttpClient);
    mock = TestBed.inject(HttpTestingController);
    notificacion = TestBed.inject(NotificacionService) as unknown as NotificacionFalsa;
    sesion = TestBed.inject(SesionService);
    router = TestBed.inject(Router);
    spyOn(router, 'navigate').and.resolveTo(true);
  });

  afterEach(() => {
    mock.verify();
    sessionStorage.clear();
  });

  function capturar(observable = http.post('/api/pedidos/1/reservar', null, { context: contextoSilencioso() })): ErrorApi[] {
    const errores: ErrorApi[] = [];
    observable.subscribe({ error: (e: ErrorApi) => errores.push(e) });
    return errores;
  }

  it('adjunta el token Bearer solo a la API', () => {
    sesion.establecer(token);
    http.get('/api/productos').subscribe();
    http.get('https://otro.example/recurso').subscribe();
    expect(mock.expectOne('/api/productos').request.headers.get('Authorization')).toBe(`Bearer ${token}`);
    expect(mock.expectOne('https://otro.example/recurso').request.headers.has('Authorization')).toBeFalse();
  });

  it('409 STOCK_INSUFICIENTE: conserva código y producto, sin notificación global', () => {
    const errores = capturar();
    mock.expectOne('/api/pedidos/1/reservar').flush(
      { status: 409, codigo: 'STOCK_INSUFICIENTE', detail: 'Stock insuficiente para NOVA-LAP-001', producto: { productoId: 1, sku: 'NOVA-LAP-001', nombre: 'Laptop', bodegaId: 1, cantidadSolicitada: 1, cantidadDisponible: 0 } },
      { status: 409, statusText: 'Conflict' },
    );
    expect(errores[0].status).toBe(409);
    expect(errores[0].codigo).toBe('STOCK_INSUFICIENTE');
    expect(errores[0].problema?.producto?.cantidadDisponible).toBe(0);
    expect(notificacion.mensajes.length).toBe(0);
  });

  it('500: no expone el detalle técnico y notifica con la referencia de soporte', () => {
    const errores = capturar(http.get('/api/productos'));
    mock.expectOne('/api/productos').flush(
      { status: 500, detail: 'Npgsql.PostgresException: SELECT * FROM nova.usuario Host=db', traceId: '00-xyz-01' },
      { status: 500, statusText: 'Server Error' },
    );
    expect(errores[0].mensaje).not.toContain('SELECT');
    expect(errores[0].mensaje).not.toContain('Host=');
    expect(notificacion.mensajes[0].tipo).toBe('error');
    expect(notificacion.mensajes[0].texto).toContain('00-xyz-01');
  });

  it('401: cierra la sesión y redirige al login', () => {
    sesion.establecer(token);
    capturar(http.get('/api/pedidos'));
    mock.expectOne('/api/pedidos').flush({ status: 401 }, { status: 401, statusText: 'Unauthorized' });
    expect(sesion.autenticado()).toBeFalse();
    expect(router.navigate).toHaveBeenCalledWith(['/login'], jasmine.any(Object));
  });

  it('403: mensaje de acceso denegado', () => {
    const errores = capturar();
    mock.expectOne('/api/pedidos/1/reservar').flush({ status: 403 }, { status: 403, statusText: 'Forbidden' });
    expect(errores[0].mensaje).toContain('no tiene permiso');
    expect(notificacion.mensajes[0].tipo).toBe('error');
  });

  it('400 y 404 usan el mensaje del servidor; error de red se informa como sin conexión', () => {
    const e400 = capturar(http.post('/api/pedidos', {}));
    mock.expectOne('/api/pedidos').flush({ status: 400, detail: 'Los datos enviados no son validos.', codigo: 'VALIDACION', errors: { ClienteId: ['x'] } }, { status: 400, statusText: 'Bad Request' });
    expect(e400[0].erroresValidacion['ClienteId']).toEqual(['x']);

    const e404 = capturar(http.get('/api/pedidos/99'));
    mock.expectOne('/api/pedidos/99').flush({ status: 404, detail: 'Pedido 99 no existe.', codigo: 'NO_ENCONTRADO' }, { status: 404, statusText: 'Not Found' });
    expect(e404[0].mensaje).toBe('Pedido 99 no existe.');

    const e0 = capturar(http.get('/api/bodegas'));
    mock.expectOne('/api/bodegas').error(new ProgressEvent('error'), { status: 0 });
    expect(e0[0].codigo).toBe('SIN_CONEXION');
  });

  it('no reintenta automáticamente un POST fallido (reserva, pago o entrega)', () => {
    const errores = capturar(http.post('/api/pedidos/1/pagar', { metodo: 'EFECTIVO' }));
    mock.expectOne('/api/pedidos/1/pagar').flush({ status: 503 }, { status: 503, statusText: 'Unavailable' });
    mock.expectNone('/api/pedidos/1/pagar');
    expect(errores.length).toBe(1);
    expect(errores[0].status).toBe(503);
  });
});
