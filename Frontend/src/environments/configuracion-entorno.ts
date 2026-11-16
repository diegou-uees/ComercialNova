export interface ConfiguracionEntorno {
  produccion: boolean;
  /** Prefijo de la API. Vacio = misma origen (proxy de desarrollo o proxy inverso en produccion). */
  apiUrl: string;
  /** Permite pegar un JWT de `dotnet user-jwts` mientras no exista endpoint de login. Nunca en produccion. */
  permitirTokenDesarrollo: boolean;
  /** Disponible igual o menor a este valor se considera stock bajo (criterio del frontend; la API no lo define). */
  umbralStockBajo: number;
  /** Minutos antes del vencimiento en que una reserva se marca como proxima a vencer. */
  minutosAlertaVencimiento: number;
  /** Tope de paginas de 100 registros que el dashboard consulta para calcular indicadores. */
  maxPaginasDashboard: number;
  /** Tope de pedidos cuyo detalle se consulta para componer la vista de reservas. */
  maxPedidosVistaReservas: number;
  /** El backend actual no permite reservar de nuevo un pedido RESERVA_VENCIDA (UNIQUE detalle_id). */
  permitirRenovarReservaVencida: boolean;
  zonaHoraria: string;
}
