import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { FacturaDto } from '../../core/models/api.models';
import { urlApi } from '../../core/services/api-url';
import { contextoSilencioso } from '../../core/services/contexto-http';

@Injectable({ providedIn: 'root' })
export class FacturasService {
  private readonly http = inject(HttpClient);

  obtener(id: number): Observable<FacturaDto> {
    return this.http.get<FacturaDto>(urlApi(`/api/facturas/${id}`), { context: contextoSilencioso() });
  }

  porPedido(pedidoId: number): Observable<FacturaDto> {
    return this.http.get<FacturaDto>(urlApi(`/api/facturas/pedido/${pedidoId}`), { context: contextoSilencioso() });
  }
}
