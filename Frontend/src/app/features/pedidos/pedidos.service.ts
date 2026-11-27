import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import {
  CrearPedidoRequest, FacturaDto, PagarPedidoRequest, PedidoDto, PedidoFiltro, PedidoResumenDto, ResultadoPaginado,
} from '../../core/models/api.models';
import { aParametros, urlApi } from '../../core/services/api-url';
import { contextoSilencioso } from '../../core/services/contexto-http';
import { ResultadoAcumulado, recorrerPaginas } from '../../core/services/paginacion';

/**
 * Pedidos. Las operaciones de reserva, pago, entrega y cancelacion solo invocan la API;
 * no hay calculos locales de stock. Ninguna operacion POST se reintenta automaticamente.
 */
@Injectable({ providedIn: 'root' })
export class PedidosService {
  private readonly http = inject(HttpClient);

  listar(filtro: PedidoFiltro): Observable<ResultadoPaginado<PedidoResumenDto>> {
    return this.http.get<ResultadoPaginado<PedidoResumenDto>>(urlApi('/api/pedidos'), { params: aParametros(filtro) });
  }

  todos(filtro: Omit<PedidoFiltro, 'pagina' | 'tamanoPagina'>, maximoPaginas: number): Observable<ResultadoAcumulado<PedidoResumenDto>> {
    return recorrerPaginas((pagina, tamanoPagina) => this.listar({ ...filtro, pagina, tamanoPagina }), maximoPaginas);
  }

  obtener(id: number): Observable<PedidoDto> {
    return this.http.get<PedidoDto>(urlApi(`/api/pedidos/${id}`), { context: contextoSilencioso() });
  }

  crear(solicitud: CrearPedidoRequest): Observable<PedidoDto> {
    return this.http.post<PedidoDto>(urlApi('/api/pedidos'), solicitud, { context: contextoSilencioso() });
  }

  reservar(id: number): Observable<PedidoDto> {
    return this.http.post<PedidoDto>(urlApi(`/api/pedidos/${id}/reservar`), null, { context: contextoSilencioso() });
  }

  pagar(id: number, solicitud: PagarPedidoRequest): Observable<FacturaDto> {
    return this.http.post<FacturaDto>(urlApi(`/api/pedidos/${id}/pagar`), solicitud, { context: contextoSilencioso() });
  }

  entregar(id: number): Observable<PedidoDto> {
    return this.http.post<PedidoDto>(urlApi(`/api/pedidos/${id}/entregar`), null, { context: contextoSilencioso() });
  }

  cancelar(id: number): Observable<PedidoDto> {
    return this.http.post<PedidoDto>(urlApi(`/api/pedidos/${id}/cancelar`), null, { context: contextoSilencioso() });
  }
}
