import fs from 'node:fs';
import puppeteer from 'puppeteer-core';
const axe = fs.readFileSync('node_modules/axe-core/axe.min.js', 'utf8');
const b64 = (o) => Buffer.from(JSON.stringify(o)).toString('base64url');
const token = `${b64({ alg: 'none' })}.${b64({ sub: '2', exp: Math.floor(Date.now() / 1000) + 3600 })}.maqueta`;
const nav = await puppeteer.launch({ executablePath: '/usr/bin/google-chrome', args: ['--no-sandbox'] });
const p = await nav.newPage();
await p.setViewport({ width: 1366, height: 900 });
const rutas = ['/login', '/dashboard', '/pedidos', '/pedidos/4', '/pedidos/nuevo', '/pagos/4', '/facturas/34', '/inventario/existencias', '/inventario/kardex', '/entregas', '/clientes', '/productos'];
let total = 0;
for (const ruta of rutas) {
  await p.goto('http://localhost:4300/', { waitUntil: 'networkidle0' });
  await p.evaluate((t, login) => (login ? sessionStorage.clear() : sessionStorage.setItem('cn.token', t)), token, ruta === '/login');
  await p.goto('http://localhost:4300' + ruta, { waitUntil: 'networkidle0' });
  await new Promise((r) => setTimeout(r, 600));
  await p.evaluate(axe);
  const r = await p.evaluate(async () => {
    // Se excluye la franja de la maqueta, que no forma parte de la aplicacion.
    const res = await window.axe.run({ exclude: [['body > div[style*="position:fixed"]']] }, { runOnly: { type: 'tag', values: ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa'] } });
    return res.violations.map((v) => `${v.impact} ${v.id}: ${v.nodes.length} nodo(s) · ${v.nodes[0].target.join(' ')}`);
  });
  total += r.length;
  console.log(ruta.padEnd(24), r.length ? '\n   ' + r.join('\n   ') : 'sin violaciones');
}
console.log('Total de reglas incumplidas:', total);
await nav.close();
