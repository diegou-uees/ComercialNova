import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ActualizarProductoRequest, ProductoDto, ProductoFiltro, ResultadoPaginado } from '../../core/models/api.models';
import { aParametros, urlApi } from '../../core/services/api-url';
import { contextoSilencioso } from '../../core/services/contexto-http';
import { ResultadoAcumulado, recorrerPaginas } from '../../core/services/paginacion';

@Injectable({ providedIn: 'root' })
export class ProductosService {
  private readonly http = inject(HttpClient);

  listar(filtro: ProductoFiltro): Observable<ResultadoPaginado<ProductoDto>> {
    return this.http.get<ResultadoPaginado<ProductoDto>>(urlApi('/api/productos'), { params: aParametros(filtro) });
  }

  obtener(id: number): Observable<ProductoDto> {
    return this.http.get<ProductoDto>(urlApi(`/api/productos/${id}`), { context: contextoSilencioso() });
  }

  /** Edita el producto con control optimista: el componente maneja el 409 VERSION_DESACTUALIZADA. */
  actualizar(id: number, datos: ActualizarProductoRequest): Observable<ProductoDto> {
    return this.http.put<ProductoDto>(urlApi(`/api/productos/${id}`), datos, { context: contextoSilencioso() });
  }

  /** Todos los productos que cumplen el filtro (hasta `maximoPaginas` x 100). */
  todos(filtro: Omit<ProductoFiltro, 'pagina' | 'tamanoPagina'>, maximoPaginas = 10): Observable<ResultadoAcumulado<ProductoDto>> {
    return recorrerPaginas((pagina, tamanoPagina) => this.listar({ ...filtro, pagina, tamanoPagina }), maximoPaginas);
  }
}
