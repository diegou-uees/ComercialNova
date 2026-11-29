import { HttpClient, HttpContext } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, map, of, switchMap } from 'rxjs';
import { urlApi } from '../../core/services/api-url';
import { SIN_NOTIFICACION_GLOBAL } from '../../core/services/contexto-http';
import { PedidosService } from '../pedidos/pedidos.service';

export interface EstadoSalud {
  ok: boolean;
  detalle: string;
}

@Injectable({ providedIn: 'root' })
export class ConfiguracionService {
  private readonly http = inject(HttpClient);
  private readonly pedidos = inject(PedidosService);

  /** GET /health (anonimo): conexion a PostgreSQL y presencia de las funciones de nova. */
  salud(): Observable<EstadoSalud> {
    return this.http.get(urlApi('/health'), { responseType: 'text', context: new HttpContext().set(SIN_NOTIFICACION_GLOBAL, true) }).pipe(
      map((t) => ({ ok: true, detalle: t || 'Healthy' })),
      catchError((e: { status?: number }) => of({ ok: false, detalle: e.status === 503 ? 'Unhealthy (503)' : 'Sin respuesta' })),
    );
  }

  /**
   * DATO DERIVADO, no el parametro: duracion (min) de la reserva mas reciente entre pedidos RESERVADO.
   * Sirve como referencia mientras no exista GET /api/parametros.
   */
  duracionUltimaReserva(): Observable<{ minutos: number; pedidoId: number } | null> {
    return this.pedidos.listar({ estado: 'RESERVADO', tamanoPagina: 1 }).pipe(
      switchMap((r) => (r.items[0] ? this.pedidos.obtener(r.items[0].pedidoId) : of(null))),
      map((p) => {
        const reserva = p?.reservas[0];
        if (!p || !reserva) return null;
        const minutos = Math.round((new Date(reserva.fechaVencimiento).getTime() - new Date(reserva.fechaReserva).getTime()) / 60000);
        return { minutos, pedidoId: p.pedidoId };
      }),
      catchError(() => of(null)),
    );
  }
}
