import puppeteer from 'puppeteer-core';
const salida = process.argv[2];
const b64 = (o) => Buffer.from(JSON.stringify(o)).toString('base64url');
// Token SIN firma valida: la maqueta no valida tokens. Solo sirve para que el frontend muestre la sesion.
const token = `${b64({ alg: 'none' })}.${b64({ sub: '2', exp: Math.floor(Date.now() / 1000) + 3600 })}.maqueta`;

const navegador = await puppeteer.launch({ executablePath: '/usr/bin/google-chrome', args: ['--no-sandbox', '--lang=es-EC'] });
const pagina = await navegador.newPage();
await pagina.emulateTimezone('America/Guayaquil');
const espera = (ms) => new Promise((r) => setTimeout(r, ms));
async function captura(nombre, ruta, { ancho = 1366, alto = 900, completa = true, sesion = true, accion } = {}) {
  await pagina.setViewport({ width: ancho, height: alto });
  await pagina.goto('http://localhost:4300/', { waitUntil: 'networkidle0' });
  await pagina.evaluate((t, s) => (s ? sessionStorage.setItem('cn.token', t) : sessionStorage.clear()), token, sesion);
  await pagina.goto('http://localhost:4300' + ruta, { waitUntil: 'networkidle0' });
  await espera(700);
  if (accion) await accion();
  await pagina.screenshot({ path: `${salida}/${nombre}.png`, fullPage: completa });
  console.log('ok', nombre);
}
const clicTexto = async (texto) => {
  await pagina.evaluate((t) => [...document.querySelectorAll('button')].find((b) => b.textContent.includes(t)).click(), texto);
  await espera(800);
};

await captura('01-login', '/login', { sesion: false, completa: false });
await captura('02-dashboard', '/dashboard');
await captura('03-existencias', '/inventario/existencias');
await captura('04-pedidos', '/pedidos', { completa: false });
await captura('05-detalle-reservado', '/pedidos/4');
await captura('06-confirmar-reserva-dialogo', '/pedidos/5', { completa: false, accion: () => clicTexto('Confirmar reserva') });
await captura('07-stock-insuficiente', '/pedidos/5', { accion: async () => {
  await clicTexto('Confirmar reserva');
  await pagina.evaluate(() => [...document.querySelectorAll('mat-dialog-container button')].find((b) => b.textContent.includes('Confirmar reserva')).click());
  await espera(1200);
} });
await captura('08-confirmar-pago', '/pagos/4');
await captura('09-factura', '/facturas/34');
await captura('10-entregas', '/entregas', { completa: false, accion: async () => { await pagina.click('mat-expansion-panel-header'); await espera(800); } });
await captura('11-reservas', '/inventario/reservas', { completa: false });
await captura('12-registrar-pedido', '/pedidos/nuevo?desde=5');
await captura('13-movil-detalle', '/pedidos/4', { ancho: 390, alto: 844 });
await navegador.close();
