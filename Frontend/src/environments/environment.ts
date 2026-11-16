import { ConfiguracionEntorno } from './configuracion-entorno';

/**
 * Produccion. `apiUrl` vacio = misma origen: publique el frontend detras del mismo dominio que la API
 * (proxy inverso) o reemplace este valor en el pipeline de despliegue. La API no tiene CORS configurado.
 */
export const environment: ConfiguracionEntorno = {
  produccion: true,
  apiUrl: 'http://localhost:5080',
  permitirTokenDesarrollo: false,
  umbralStockBajo: 3,
  minutosAlertaVencimiento: 10,
  maxPaginasDashboard: 5,
  maxPedidosVistaReservas: 50,
  permitirRenovarReservaVencida: false,
  zonaHoraria: 'America/Guayaquil',
};
