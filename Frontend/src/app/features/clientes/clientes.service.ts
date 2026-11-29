import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ClienteDto, ClienteFiltro, ResultadoPaginado } from '../../core/models/api.models';
import { aParametros, urlApi } from '../../core/services/api-url';
import { contextoSilencioso } from '../../core/services/contexto-http';

@Injectable({ providedIn: 'root' })
export class ClientesService {
  private readonly http = inject(HttpClient);

  listar(filtro: ClienteFiltro): Observable<ResultadoPaginado<ClienteDto>> {
    return this.http.get<ResultadoPaginado<ClienteDto>>(urlApi('/api/clientes'), { params: aParametros(filtro) });
  }

  obtener(id: number): Observable<ClienteDto> {
    return this.http.get<ClienteDto>(urlApi(`/api/clientes/${id}`), { context: contextoSilencioso() });
  }
}
