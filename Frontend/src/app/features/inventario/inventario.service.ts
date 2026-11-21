import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { MovimientoFiltro, MovimientoInventarioDto, ResultadoPaginado, StockDto, StockFiltro } from '../../core/models/api.models';
import { aParametros, urlApi } from '../../core/services/api-url';
import { ResultadoAcumulado, recorrerPaginas } from '../../core/services/paginacion';

/** Solo lectura: la interfaz nunca modifica existencias ni el Kardex. */
@Injectable({ providedIn: 'root' })
export class InventarioService {
  private readonly http = inject(HttpClient);

  stock(filtro: StockFiltro): Observable<ResultadoPaginado<StockDto>> {
    return this.http.get<ResultadoPaginado<StockDto>>(urlApi('/api/inventario'), { params: aParametros(filtro) });
  }

  stockCompleto(filtro: Omit<StockFiltro, 'pagina' | 'tamanoPagina'>, maximoPaginas = 10): Observable<ResultadoAcumulado<StockDto>> {
    return recorrerPaginas((pagina, tamanoPagina) => this.stock({ ...filtro, pagina, tamanoPagina }), maximoPaginas);
  }

  movimientos(filtro: MovimientoFiltro): Observable<ResultadoPaginado<MovimientoInventarioDto>> {
    return this.http.get<ResultadoPaginado<MovimientoInventarioDto>>(urlApi('/api/inventario/movimientos'), {
      params: aParametros(filtro),
    });
  }
}
