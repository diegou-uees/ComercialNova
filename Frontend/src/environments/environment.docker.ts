import { ConfiguracionEntorno } from './configuracion-entorno';

/**
 * Docker: el Dockerfile copia este archivo sobre environment.ts antes de compilar. `apiUrl` vacio = misma origen:
 * nginx sirve el frontend y reenvia /api y /health al contenedor de la API, sin necesidad de CORS.
 */
export const environment: ConfiguracionEntorno = {
  produccion: true,
  apiUrl: '',
  permitirTokenDesarrollo: false,
  umbralStockBajo: 3,
  minutosAlertaVencimiento: 10,
  maxPaginasDashboard: 5,
  maxPedidosVistaReservas: 50,
  permitirRenovarReservaVencida: false,
  zonaHoraria: 'America/Guayaquil',
};
