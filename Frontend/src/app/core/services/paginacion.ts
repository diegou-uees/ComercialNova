import { Observable, EMPTY, expand, map, reduce } from 'rxjs';
import { ResultadoPaginado, TAMANO_PAGINA_MAXIMO } from '../models/api.models';

export interface ResultadoAcumulado<T> {
  items: T[];
  totalRegistros: number;
  /** true si existen mas registros de los que se consultaron por el tope de paginas. */
  truncado: boolean;
}

/**
 * Recorre paginas de 100 registros hasta agotar los datos o llegar a `maximoPaginas`.
 * Se usa donde la API no ofrece un endpoint agregado (dashboard, vista de reservas, existencias completas).
 */
export function recorrerPaginas<T>(
  consultar: (pagina: number, tamano: number) => Observable<ResultadoPaginado<T>>,
  maximoPaginas: number,
): Observable<ResultadoAcumulado<T>> {
  return consultar(1, TAMANO_PAGINA_MAXIMO).pipe(
    expand((r) => (r.pagina < r.totalPaginas && r.pagina < maximoPaginas ? consultar(r.pagina + 1, TAMANO_PAGINA_MAXIMO) : EMPTY)),
    reduce(
      (acc, r) => ({
        items: acc.items.concat(r.items),
        totalRegistros: r.totalRegistros,
        truncado: r.pagina < r.totalPaginas,
      }),
      { items: [] as T[], totalRegistros: 0, truncado: false },
    ),
    map((acc) => ({ ...acc, truncado: acc.items.length < acc.totalRegistros })),
  );
}
