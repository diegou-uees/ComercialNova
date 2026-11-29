import { Injectable, inject } from '@angular/core';
import { Observable, catchError, forkJoin, from, map, mergeMap, of, switchMap, toArray } from 'rxjs';
import { environment } from '../../../environments/environment';
import { MovimientoInventarioDto, PedidoResumenDto, StockDto } from '../../core/models/api.models';
import { ErrorApi } from '../../core/services/error-api';
import { InventarioService } from '../inventario/inventario.service';
import { PedidosService } from '../pedidos/pedidos.service';
import { vencimientoReserva } from '../pedidos/reglas-pedido';
import { ProductosService } from '../productos/productos.service';

/** Valor de un indicador: dato real o error de su consulta (cada indicador falla de forma independiente). */
export interface Indicador<T> {
  valor: T | null;
  error: ErrorApi | null;
  /** true si el tope de paginas impidio considerar todos los registros. */
  truncado?: boolean;
}

export interface PuntoVentas {
  dia: string; // yyyy-MM-dd (Ecuador)
  total: number;
  pedidos: number;
}

export interface PedidoPorVencer {
  pedidoId: number;
  cliente: string;
  vence: Date;
  minutos: number;
}

export interface ResumenDashboard {
  productosActivos: Indicador<number>;
  pedidosBorrador: Indicador<number>;
  pedidosReservados: Indicador<number>;
  ventas: Indicador<{ total: number; pedidos: number; serie: PuntoVentas[] }>;
  stockBajo: Indicador<StockDto[]>;
  porVencer: Indicador<PedidoPorVencer[]>;
  movimientos: Indicador<MovimientoInventarioDto[]>;
}

const MAX_DETALLES_RESERVADOS = 20;

/**
 * Indicadores calculados con endpoints reales. No existe GET /api/dashboard/resumen (dependencia pendiente),
 * por lo que se recorren listados con un tope de paginas (environment.maxPaginasDashboard).
 */
@Injectable({ providedIn: 'root' })
export class DashboardService {
  private readonly productos = inject(ProductosService);
  private readonly pedidos = inject(PedidosService);
  private readonly inventario = inject(InventarioService);

  resumen(dias: number, ahora = new Date()): Observable<ResumenDashboard> {
    const desde = new Date(ahora.getTime() - dias * 86_400_000).toISOString();
    const paginas = environment.maxPaginasDashboard;

    return forkJoin({
      productosActivos: this.indicador(this.productos.listar({ activo: true, tamanoPagina: 1 }).pipe(map((r) => r.totalRegistros))),
      pedidosBorrador: this.indicador(this.pedidos.listar({ estado: 'BORRADOR', tamanoPagina: 1 }).pipe(map((r) => r.totalRegistros))),
      pedidosReservados: this.indicador(this.pedidos.listar({ estado: 'RESERVADO', tamanoPagina: 1 }).pipe(map((r) => r.totalRegistros))),
      ventas: this.indicadorTruncable(
        forkJoin([
          this.pedidos.todos({ estado: 'FACTURADO', desde }, paginas),
          this.pedidos.todos({ estado: 'ENTREGADO', desde }, paginas),
        ]).pipe(map(([f, e]) => ({ valor: calcularVentas([...f.items, ...e.items], dias, ahora), truncado: f.truncado || e.truncado }))),
      ),
      stockBajo: this.indicadorTruncable(
        this.inventario.stockCompleto({}, paginas).pipe(map((r) => ({
          valor: r.items.filter((s) => s.cantidadDisponible <= environment.umbralStockBajo)
            .sort((a, b) => a.cantidadDisponible - b.cantidadDisponible),
          truncado: r.truncado,
        }))),
      ),
      porVencer: this.indicadorTruncable(this.pedidosPorVencer(ahora)),
      movimientos: this.indicador(this.inventario.movimientos({ tamanoPagina: 8 }).pipe(map((r) => r.items))),
    });
  }

  /** Pedidos RESERVADO cuya reserva activa vence dentro de la ventana de alerta (incluye ya expiradas sin procesar). */
  private pedidosPorVencer(ahora: Date): Observable<{ valor: PedidoPorVencer[]; truncado: boolean }> {
    return this.pedidos.todos({ estado: 'RESERVADO' }, 1).pipe(
      switchMap((r) => {
        const lista = r.items.slice(0, MAX_DETALLES_RESERVADOS);
        const truncado = r.totalRegistros > lista.length;
        if (!lista.length) return of({ valor: [] as PedidoPorVencer[], truncado });
        return from(lista).pipe(
          mergeMap((p) => this.pedidos.obtener(p.pedidoId), 4),
          toArray(),
          map((detalles) => ({
            truncado,
            valor: detalles
              .map((d) => {
                const vence = vencimientoReserva(d);
                return vence
                  ? { pedidoId: d.pedidoId, cliente: d.cliente, vence, minutos: Math.floor((vence.getTime() - ahora.getTime()) / 60000) }
                  : null;
              })
              .filter((x): x is PedidoPorVencer => x !== null && x.minutos <= environment.minutosAlertaVencimiento)
              .sort((a, b) => a.minutos - b.minutos),
          })),
        );
      }),
    );
  }

  private indicador<T>(fuente: Observable<T>): Observable<Indicador<T>> {
    return fuente.pipe(
      map((valor) => ({ valor, error: null })),
      catchError((e: ErrorApi) => of({ valor: null, error: e })),
    );
  }

  private indicadorTruncable<T>(fuente: Observable<{ valor: T; truncado: boolean }>): Observable<Indicador<T>> {
    return fuente.pipe(
      map(({ valor, truncado }) => ({ valor, error: null, truncado })),
      catchError((e: ErrorApi) => of({ valor: null, error: e })),
    );
  }
}

/** Agrupa ventas (pedidos FACTURADO/ENTREGADO) por dia de registro del pedido en hora de Ecuador. */
export function calcularVentas(pedidos: PedidoResumenDto[], dias: number, ahora: Date): { total: number; pedidos: number; serie: PuntoVentas[] } {
  const diaEcuador = (fecha: Date) => new Date(fecha.getTime() - 5 * 3_600_000).toISOString().slice(0, 10);
  const serie = new Map<string, PuntoVentas>();
  for (let i = dias - 1; i >= 0; i--) {
    const dia = diaEcuador(new Date(ahora.getTime() - i * 86_400_000));
    serie.set(dia, { dia, total: 0, pedidos: 0 });
  }
  for (const p of pedidos) {
    const punto = serie.get(diaEcuador(new Date(p.fecha)));
    if (punto) {
      punto.total = Math.round((punto.total + p.total) * 100) / 100;
      punto.pedidos++;
    }
  }
  const valores = [...serie.values()];
  return {
    total: Math.round(valores.reduce((t, v) => t + v.total, 0) * 100) / 100,
    pedidos: valores.reduce((t, v) => t + v.pedidos, 0),
    serie: valores,
  };
}
