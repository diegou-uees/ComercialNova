import { ConfiguracionEntorno } from './configuracion-entorno';

/** Desarrollo: `ng serve` reenvia /api y /health a http://localhost:5080 (proxy.conf.json). */
export const environment: ConfiguracionEntorno = {
  produccion: false,
  apiUrl: 'http://localhost:5080',
  permitirTokenDesarrollo: false,
  umbralStockBajo: 3,
  minutosAlertaVencimiento: 10,
  maxPaginasDashboard: 5,
  maxPedidosVistaReservas: 50,
  permitirRenovarReservaVencida: false,
  zonaHoraria: 'America/Guayaquil',
};
